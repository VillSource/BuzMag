using Elsa.Extensions;
using Elsa.Workflows;
using Elsa.Workflows.Activities;
using Elsa.Workflows.Management;
using Elsa.Workflows.Management.Extensions;
using Elsa.Workflows.Memory;
using Elsa.Workflows.Models;
using Elsa.Workflows.Options;
using Elsa.Workflows.Runtime;
using Elsa.Workflows.UIHints;
using Elsa.Workflows.UIHints.Dropdown;
using FSH.Framework.Eventing;
using FSH.Framework.Eventing.Abstractions;
using FSH.Framework.Eventing.InMemory;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging.Abstractions;
using NSubstitute;
using Shouldly;
using Villsource.BuzMag.Workflows.Activities;
using Villsource.BuzMag.Workflows.Activities.OptionsProviders;
using Villsource.BuzMag.Workflows.Constants;
using Villsource.BuzMag.Workflows.Contracts.Constants;
using Villsource.BuzMag.Workflows.Contracts.Events;
using Villsource.BuzMag.Workflows.Data;
using Villsource.BuzMag.Workflows.Domain.Tasks;
using Villsource.BuzMag.Workflows.Events;
using Xunit;

namespace Villsource.BuzMag.Workflows.Tests;

public sealed class WorkflowStatusRoutingTests
{
    [Theory]
    [InlineData("people", "leave-request", "UpdateWfStatus:people:leave-request")]
    [InlineData("  People ", " Leave-Request ", "UpdateWfStatus:people:leave-request")]
    public void WorkflowStatusChannels_Build_Should_Normalize_To_Lowercase(
        string sourceName,
        string objectType,
        string expected)
    {
        WorkflowStatusChannels.Build(sourceName, objectType).ShouldBe(expected);
    }

    [Theory]
    [InlineData("", "leave-request")]
    [InlineData("   ", "leave-request")]
    [InlineData("people", "")]
    [InlineData("people", "   ")]
    public void WorkflowStatusChannels_Build_Should_Throw_When_Segment_Empty(
        string sourceName,
        string objectType)
    {
        Should.Throw<ArgumentException>(() => WorkflowStatusChannels.Build(sourceName, objectType));
    }

    [Fact]
    public async Task UpdateWorkflowStatusActivity_Should_Be_Registered_In_Activity_Registry()
    {
        await using var sp = BuildElsaServiceProvider();
        var populator = sp.GetRequiredService<IActivityRegistryPopulator>();
        await populator.PopulateRegistryAsync();
        var registry = sp.GetRequiredService<IActivityRegistry>();

        var descriptor = registry.Find(d => d.ClrType == typeof(UpdateObjectStatusActivity));
        descriptor.ShouldNotBeNull();
        descriptor.Category.ShouldBe(WorkflowActivityConstants.Category);
        descriptor.DisplayName.ShouldBe("Update Object Status");
        descriptor.Kind.ShouldBe(ActivityKind.Task);
        descriptor.Inputs.Select(i => i.Name).ShouldContain(nameof(UpdateObjectStatusActivity.Status));
        descriptor.Inputs.Select(i => i.Name).ShouldContain(nameof(UpdateObjectStatusActivity.Reason));
        descriptor.Inputs.Select(i => i.Name).ShouldContain(nameof(UpdateObjectStatusActivity.Context));
        descriptor.Inputs.Select(i => i.Name).ShouldNotContain("SourceName");
        descriptor.Inputs.Select(i => i.Name).ShouldNotContain("ObjectType");

        var statusInput = descriptor.Inputs.Single(i => i.Name == nameof(UpdateObjectStatusActivity.Status));
        statusInput.UIHint.ShouldBe(InputUIHints.DropDown);
        statusInput.DefaultValue.ShouldBe(nameof(WorkflowStatusType.Approved));
        statusInput.UISpecifications.ShouldNotBeNull();
        statusInput.UISpecifications.ShouldContainKey(InputUIHints.DropDown);

        var dropDownProps = statusInput.UISpecifications[InputUIHints.DropDown].ShouldBeOfType<DropDownProps>();
        dropDownProps.SelectList.ShouldNotBeNull();
        dropDownProps.SelectList.Items.Select(i => (i.Text, i.Value)).ShouldBe(
        [
            ("Submitted", nameof(WorkflowStatusType.Submitted)),
            ("Approved", nameof(WorkflowStatusType.Approved)),
            ("Rejected", nameof(WorkflowStatusType.Rejected)),
            ("Withdrawn", nameof(WorkflowStatusType.Withdrawn)),
            ("Returned", nameof(WorkflowStatusType.Returned)),
            ("Cancelled", nameof(WorkflowStatusType.Cancelled))
        ]);
    }

    [Fact]
    public async Task UpdateWorkflowStatusActivity_Should_AutoResolve_SourceName_And_ObjectType_And_Route_To_Matching_Consumer()
    {
        var leaveConsumer = new RecordingStatusConsumer();
        var onboardingConsumer = new RecordingStatusConsumer();

        await using var sp = BuildElsaServiceProvider(services =>
        {
            services.AddKeyedSingleton<IWorkflowStatusUpdatedConsumer>(
                WorkflowStatusChannels.Build("people", "leave-request"),
                leaveConsumer);
            services.AddKeyedSingleton<IWorkflowStatusUpdatedConsumer>(
                WorkflowStatusChannels.Build("people", "onboarding"),
                onboardingConsumer);
        });

        var populator = sp.GetRequiredService<IActivityRegistryPopulator>();
        await populator.PopulateRegistryAsync();

        var activity = new UpdateObjectStatusActivity
        {
            Id = "update-status-1",
            Status = new Input<string>("Approved"),
            Reason = new Input<string?>("Approved by manager"),
            Context = new Input<Dictionary<string, object?>?>(
                new Dictionary<string, object?> { ["approvedBy"] = "mgr-1" })
        };

        var workflow = new Workflow
        {
            Identity = new WorkflowIdentity("wf-leave-approval", 1, "wf-leave-approval-v1"),
            Root = activity
        };

        await using var scope = sp.CreateAsyncScope();
        var runner = scope.ServiceProvider.GetRequiredService<IWorkflowRunner>();
        var result = await runner.RunAsync(workflow, new RunWorkflowOptions
        {
            CorrelationId = "LV-2026120001",
            Input = new Dictionary<string, object>
            {
                [WorkflowInputKeys.SourceName] = "People",
                [WorkflowInputKeys.ObjectType] = "Leave-Request",
                [WorkflowInputKeys.CorrelationId] = "LV-2026120001"
            }
        });

        result.WorkflowState.Status.ShouldBe(WorkflowStatus.Finished);

        leaveConsumer.ReceivedEvents.Count.ShouldBe(1);
        var received = leaveConsumer.ReceivedEvents.Single();
        received.Status.ShouldBe("Approved");
        received.Reason.ShouldBe("Approved by manager");
        received.CorrelationId.ShouldBe("LV-2026120001");
        received.SourceName.ShouldBe("People");
        received.ObjectType.ShouldBe("Leave-Request");
        received.Channel.ShouldBe("UpdateWfStatus:people:leave-request");
        received.WorkflowDefinitionId.ShouldBe("wf-leave-approval");
        received.WorkflowInstanceId.ShouldBe(result.WorkflowState.Id);
        received.Context.ShouldNotBeNull();
        received.Context!["approvedBy"].ShouldBe("mgr-1");

        onboardingConsumer.ReceivedEvents.ShouldBeEmpty();
    }

    [Fact]
    public async Task UpdateWorkflowStatusActivity_Should_Fallback_To_Workflow_Variables_When_Workflow_Inputs_Are_Null_Or_Empty()
    {
        var leaveConsumer = new RecordingStatusConsumer();

        await using var sp = BuildElsaServiceProvider(services =>
        {
            services.AddKeyedSingleton<IWorkflowStatusUpdatedConsumer>(
                WorkflowStatusChannels.Build("leave", "lv"),
                leaveConsumer);
        });

        var populator = sp.GetRequiredService<IActivityRegistryPopulator>();
        await populator.PopulateRegistryAsync();

        var sourceNameVar = new Variable<string>(WorkflowInputKeys.SourceName, "Leave");
        var objectTypeVar = new Variable<string>(WorkflowInputKeys.ObjectType, "LV");

        var activity = new UpdateObjectStatusActivity
        {
            Id = "update-status-vars",
            Status = new Input<string>(nameof(WorkflowStatusType.Returned)),
            Reason = new Input<string?>("Needs revision")
        };

        var workflow = new Workflow
        {
            Identity = new WorkflowIdentity("wf-leave-vars", 1, "wf-leave-vars-v1"),
            Variables = [sourceNameVar, objectTypeVar],
            Root = activity
        };

        await using var scope = sp.CreateAsyncScope();
        var runner = scope.ServiceProvider.GetRequiredService<IWorkflowRunner>();
        var result = await runner.RunAsync(workflow, new RunWorkflowOptions
        {
            CorrelationId = "LV-2026120099",
            Input = new Dictionary<string, object>
            {
                [WorkflowInputKeys.SourceName] = "   ",
                [WorkflowInputKeys.ObjectType] = ""
            }
        });

        result.WorkflowState.Status.ShouldBe(WorkflowStatus.Finished);
        result.WorkflowState.Incidents.Select(i => i.Message).ShouldBeEmpty();

        leaveConsumer.ReceivedEvents.Count.ShouldBe(1);
        var received = leaveConsumer.ReceivedEvents.Single();
        received.SourceName.ShouldBe("Leave");
        received.ObjectType.ShouldBe("LV");
        received.Channel.ShouldBe("UpdateWfStatus:leave:lv");
        received.Status.ShouldBe(nameof(WorkflowStatusType.Returned));
    }

    [Fact]
    public async Task UpdateWorkflowStatusActivity_Should_Fault_When_SourceName_Or_ObjectType_Missing()
    {
        var eventBus = Substitute.For<IEventBus>();

        await using var sp = BuildElsaServiceProvider(
            services => services.AddSingleton(eventBus),
            useRealInMemoryBus: false);

        var populator = sp.GetRequiredService<IActivityRegistryPopulator>();
        await populator.PopulateRegistryAsync();

        var activity = new UpdateObjectStatusActivity
        {
            Id = "update-status-missing",
            Status = new Input<string>(nameof(WorkflowStatusType.Returned))
        };

        await using var scope = sp.CreateAsyncScope();
        var runner = scope.ServiceProvider.GetRequiredService<IWorkflowRunner>();
        var result = await runner.RunAsync(activity, new RunWorkflowOptions
        {
            CorrelationId = "CO-2026120009"
        });

        result.WorkflowState.Incidents.ShouldNotBeEmpty();
        result.WorkflowState.Incidents.Single().Message.ShouldContain(WorkflowInputKeys.SourceName);
        await eventBus.DidNotReceive().PublishAsync(Arg.Any<IIntegrationEvent>(), Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task BuzMagInitFlowActivity_Should_Be_Registered_With_DisplayName_BuzMag_Init_Flow()
    {
        await using var sp = BuildElsaServiceProvider();
        var populator = sp.GetRequiredService<IActivityRegistryPopulator>();
        await populator.PopulateRegistryAsync();
        var registry = sp.GetRequiredService<IActivityRegistry>();

        var descriptor = registry.Find(d => d.ClrType == typeof(BuzMagInitFlowActivity));
        descriptor.ShouldNotBeNull();
        descriptor.Category.ShouldBe(WorkflowActivityConstants.Category);
        descriptor.DisplayName.ShouldBe("BuzMag Init Flow");
        descriptor.Kind.ShouldBe(ActivityKind.Task);
    }

    [Theory]
    [InlineData("sourceName", "objectType")]
    [InlineData("SourceName", "ObjectType")]
    public async Task BuzMagInitFlowActivity_Should_Save_Lower_Or_Upper_CamelCase_Inputs_To_Workflow_Variables(
        string sourceNameKey,
        string objectTypeKey)
    {
        await using var sp = BuildElsaServiceProvider();
        var populator = sp.GetRequiredService<IActivityRegistryPopulator>();
        await populator.PopulateRegistryAsync();

        var initActivity = new BuzMagInitFlowActivity { Id = "init-flow-1" };
        var workflow = new Workflow
        {
            Identity = new WorkflowIdentity("wf-init-test", 1, "wf-init-test-v1"),
            Root = initActivity
        };

        await using var scope = sp.CreateAsyncScope();
        var runner = scope.ServiceProvider.GetRequiredService<IWorkflowRunner>();
        var result = await runner.RunAsync(workflow, new RunWorkflowOptions
        {
            CorrelationId = "LV-2026120100",
            Input = new Dictionary<string, object>
            {
                [sourceNameKey] = "Leave",
                [objectTypeKey] = "LV"
            }
        });

        result.WorkflowState.Status.ShouldBe(WorkflowStatus.Finished);
        result.WorkflowState.Incidents.Select(i => i.Message).ShouldBeEmpty();

        var sourceVar = workflow.Variables.Single(v => v.Name == WorkflowInputKeys.SourceName);
        var objectVar = workflow.Variables.Single(v => v.Name == WorkflowInputKeys.ObjectType);

        sourceVar.Get(result.WorkflowExecutionContext.MemoryRegister).ShouldBe("Leave");
        objectVar.Get(result.WorkflowExecutionContext.MemoryRegister).ShouldBe("LV");
        result.WorkflowState.Properties[WorkflowInputKeys.SourceName].ShouldBe("Leave");
        result.WorkflowState.Properties[WorkflowInputKeys.ObjectType].ShouldBe("LV");
    }

    [Fact]
    public async Task UpdateObjectStatusActivity_Should_Fallback_To_Workflow_Properties_When_Input_And_Variables_Are_Missing()
    {
        var leaveConsumer = new RecordingStatusConsumer();

        await using var sp = BuildElsaServiceProvider(services =>
        {
            services.AddKeyedSingleton<IWorkflowStatusUpdatedConsumer>(
                WorkflowStatusChannels.Build("leave", "lv"),
                leaveConsumer);
        });

        var populator = sp.GetRequiredService<IActivityRegistryPopulator>();
        await populator.PopulateRegistryAsync();

        var activity = new UpdateObjectStatusActivity
        {
            Id = "update-status-props",
            Status = new Input<string>(nameof(WorkflowStatusType.Approved)),
            Reason = new Input<string?>("Resolved from workflow properties")
        };

        var workflow = new Workflow
        {
            Identity = new WorkflowIdentity("wf-leave-props", 1, "wf-leave-props-v1"),
            Root = activity
        };

        await using var scope = sp.CreateAsyncScope();
        var runner = scope.ServiceProvider.GetRequiredService<IWorkflowRunner>();
        var result = await runner.RunAsync(workflow, new RunWorkflowOptions
        {
            CorrelationId = "LV-2026120101",
            Properties = new Dictionary<string, object>
            {
                [WorkflowInputKeys.SourceName] = "Leave",
                [WorkflowInputKeys.ObjectType] = "LV"
            }
        });

        result.WorkflowState.Status.ShouldBe(WorkflowStatus.Finished);
        result.WorkflowState.Incidents.Select(i => i.Message).ShouldBeEmpty();

        leaveConsumer.ReceivedEvents.Count.ShouldBe(1);
        var received = leaveConsumer.ReceivedEvents.Single();
        received.SourceName.ShouldBe("Leave");
        received.ObjectType.ShouldBe("LV");
        received.Channel.ShouldBe("UpdateWfStatus:leave:lv");
        received.Status.ShouldBe(nameof(WorkflowStatusType.Approved));
    }

    [Fact]
    public async Task AddWorkflowStatusConsumer_Should_Support_Multiple_Consumers_On_Same_Channel_And_Isolate_Others()
    {
        var recorder = new SharedEventRecorder();

        var services = new ServiceCollection();
        services.AddLogging();
        WorkflowTaskTests.AddTaskDatabase(services);
        services.AddSingleton(recorder);
        services.AddSingleton<IEventTenantScope, NullEventTenantScope>();
        services.AddSingleton<IEventBus, InMemoryEventBus>();
        services.AddScoped<IIntegrationEventHandler<WorkflowStatusUpdatedIntegrationEvent>, WorkflowStatusChannelRouter>();

        // Consumer-side registration via Workflows.Contracts extension method (case-insensitive normalization)
        services.AddWorkflowStatusConsumer<LeaveConsumerOne>("People", "Leave-Request");
        services.AddWorkflowStatusConsumer<LeaveConsumerTwo>("people", "leave-request");
        services.AddWorkflowStatusConsumer<OtherChannelConsumer>("people", "expense-claim");

        await using var sp = services.BuildServiceProvider();
        var eventBus = sp.GetRequiredService<IEventBus>();

        var statusEvent = new WorkflowStatusUpdatedIntegrationEvent(
            Id: Guid.CreateVersion7(),
            OccurredOnUtc: DateTime.UtcNow,
            TenantId: "one",
            CorrelationId: "LV-2026120001",
            Source: "Workflows",
            SourceName: "people",
            ObjectType: "leave-request",
            WorkflowDefinitionId: "wf-leave",
            WorkflowInstanceId: "inst-1",
            Status: "Cancelled");

        await eventBus.PublishAsync(statusEvent);
        await eventBus.PublishAsync(statusEvent);

        recorder.Calls.ShouldBe(["LeaveConsumerOne:Cancelled", "LeaveConsumerTwo:Cancelled"]);
    }

    [Fact]
    public async Task Router_updates_only_the_matching_document_even_without_consumers()
    {
        var services = new ServiceCollection();
        services.AddLogging();
        WorkflowTaskTests.AddTaskDatabase(services);
        await using var sp = services.BuildServiceProvider();
        await using var scope = sp.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<WorkflowsDbContext>();
        var router = new WorkflowStatusChannelRouter(scope.ServiceProvider, db, NullLogger<WorkflowStatusChannelRouter>.Instance);
        var statusEvent = new WorkflowStatusUpdatedIntegrationEvent(
            Id: Guid.CreateVersion7(),
            OccurredOnUtc: DateTime.UtcNow,
            TenantId: null,
            CorrelationId: "LV-999",
            Source: "Workflows",
            SourceName: "unregistered-source",
            ObjectType: "unregistered-type",
            WorkflowDefinitionId: "wf-1",
            WorkflowInstanceId: "inst-1",
            Status: "Approved");

        static WorkflowTask Document(string instance, string correlation, string type) => new()
        {
            InstanceId = instance, DefinitionId = "wf-1", CorrelationId = correlation,
            SourceName = "Unregistered-Source", ObjectType = type, OwnerUserId = Guid.NewGuid(),
            InitiatorUserId = Guid.NewGuid(), DocumentId = "doc", Title = "Document"
        };
        var target = Document("inst-1", "LV-999", "Unregistered-Type");
        db.WorkflowTasks.AddRange(target, Document("inst-2", "LV-999", "unregistered-type"),
            Document("inst-1", "LV-998", "unregistered-type"), Document("inst-1", "LV-999", "other"));
        await db.SaveChangesAsync();
        await router.HandleAsync(statusEvent with { Revision = 2 });
        await router.HandleAsync(statusEvent with { Revision = 2 });
        await router.HandleAsync(statusEvent with { Id = Guid.NewGuid(), Status = "Submitted", Revision = 1 });
        await router.HandleAsync(statusEvent with { Id = Guid.NewGuid(), Status = "Returned" });
        var updated = await db.WorkflowTasks.AsNoTracking().SingleAsync(t => t.Status != null);
        updated.Id.ShouldBe(target.Id);
        updated.Status.ShouldBe("Approved");
        target.Cancel("Cancelled by owner");
        await db.SaveChangesAsync();
        await router.HandleAsync(statusEvent with { Id = Guid.NewGuid(), Revision = 3, Status = "Rejected" });
        (await db.WorkflowTasks.AsNoTracking().SingleAsync(t => t.Id == target.Id)).Status.ShouldBe("Approved");
        await Should.ThrowAsync<InvalidOperationException>(() =>
            router.HandleAsync(statusEvent with { TenantId = "other" }));
    }

    private static ServiceProvider BuildElsaServiceProvider(
        Action<IServiceCollection>? configure = null,
        bool useRealInMemoryBus = true)
    {
        var services = new ServiceCollection();
        services.AddLogging();
        services.AddElsa(elsa =>
        {
            elsa.UseWorkflowManagement();
            elsa.UseWorkflowRuntime();
        });

        WorkflowTaskTests.AddTaskDatabase(services);
        services.AddScoped<IPropertyUIHandler, WorkflowStatusOptionsProvider>();
        services.AddActivitiesFrom<WorkflowsModule>();

        if (useRealInMemoryBus)
        {
            services.AddSingleton<IEventTenantScope, NullEventTenantScope>();
            services.AddSingleton<IEventBus, InMemoryEventBus>();
            services.AddScoped<IIntegrationEventHandler<WorkflowStatusUpdatedIntegrationEvent>, WorkflowStatusChannelRouter>();
        }

        configure?.Invoke(services);
        return services.BuildServiceProvider();
    }

    private sealed class RecordingStatusConsumer : IWorkflowStatusUpdatedConsumer
    {
        public List<WorkflowStatusUpdatedIntegrationEvent> ReceivedEvents { get; } = [];

        public Task HandleAsync(WorkflowStatusUpdatedIntegrationEvent integrationEvent, CancellationToken ct = default)
        {
            ReceivedEvents.Add(integrationEvent);
            return Task.CompletedTask;
        }
    }

    private sealed class SharedEventRecorder
    {
        public List<string> Calls { get; } = [];
    }

#pragma warning disable CA1812 // Instantiated via keyed DI container during tests.
    private sealed class LeaveConsumerOne(SharedEventRecorder recorder) : IWorkflowStatusUpdatedConsumer
    {
        public Task HandleAsync(WorkflowStatusUpdatedIntegrationEvent integrationEvent, CancellationToken ct = default)
        {
            recorder.Calls.Add($"{nameof(LeaveConsumerOne)}:{integrationEvent.Status}");
            return Task.CompletedTask;
        }
    }

    private sealed class LeaveConsumerTwo(SharedEventRecorder recorder) : IWorkflowStatusUpdatedConsumer
    {
        public Task HandleAsync(WorkflowStatusUpdatedIntegrationEvent integrationEvent, CancellationToken ct = default)
        {
            recorder.Calls.Add($"{nameof(LeaveConsumerTwo)}:{integrationEvent.Status}");
            return Task.CompletedTask;
        }
    }

    private sealed class OtherChannelConsumer(SharedEventRecorder recorder) : IWorkflowStatusUpdatedConsumer
    {
        public Task HandleAsync(WorkflowStatusUpdatedIntegrationEvent integrationEvent, CancellationToken ct = default)
        {
            recorder.Calls.Add($"{nameof(OtherChannelConsumer)}:{integrationEvent.Status}");
            return Task.CompletedTask;
        }
    }
#pragma warning restore CA1812
}

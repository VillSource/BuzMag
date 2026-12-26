using Elsa.Extensions;
using Elsa.Workflows;
using Elsa.Workflows.Activities;
using Elsa.Workflows.Management;
using Elsa.Workflows.Management.Extensions;
using Elsa.Workflows.Models;
using Elsa.Workflows.Options;
using Elsa.Workflows.Runtime;
using FSH.Framework.Eventing;
using FSH.Framework.Eventing.Abstractions;
using FSH.Framework.Eventing.InMemory;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging.Abstractions;
using NSubstitute;
using Shouldly;
using Villsource.BuzMag.Workflows.Activities;
using Villsource.BuzMag.Workflows.Constants;
using Villsource.BuzMag.Workflows.Contracts.Constants;
using Villsource.BuzMag.Workflows.Contracts.Events;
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

        var descriptor = registry.Find(d => d.ClrType == typeof(UpdateWorkflowStatusActivity));
        descriptor.ShouldNotBeNull();
        descriptor.Category.ShouldBe(WorkflowActivityConstants.Category);
        descriptor.DisplayName.ShouldBe("Update Workflow Status");
        descriptor.Kind.ShouldBe(ActivityKind.Task);
        descriptor.Inputs.Select(i => i.Name).ShouldContain(nameof(UpdateWorkflowStatusActivity.Status));
        descriptor.Inputs.Select(i => i.Name).ShouldContain(nameof(UpdateWorkflowStatusActivity.Reason));
        descriptor.Inputs.Select(i => i.Name).ShouldContain(nameof(UpdateWorkflowStatusActivity.SourceName));
        descriptor.Inputs.Select(i => i.Name).ShouldContain(nameof(UpdateWorkflowStatusActivity.ObjectType));
        descriptor.Inputs.Select(i => i.Name).ShouldContain(nameof(UpdateWorkflowStatusActivity.Context));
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

        var activity = new UpdateWorkflowStatusActivity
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
    public async Task UpdateWorkflowStatusActivity_Should_Respect_Explicit_SourceName_And_ObjectType_Overrides()
    {
        var eventBus = Substitute.For<IEventBus>();
        WorkflowStatusUpdatedIntegrationEvent? published = null;
        eventBus.PublishAsync(
                Arg.Do<IIntegrationEvent>(e => published = e as WorkflowStatusUpdatedIntegrationEvent),
                Arg.Any<CancellationToken>())
            .Returns(Task.CompletedTask);

        await using var sp = BuildElsaServiceProvider(
            services => services.AddSingleton(eventBus),
            useRealInMemoryBus: false);

        var populator = sp.GetRequiredService<IActivityRegistryPopulator>();
        await populator.PopulateRegistryAsync();

        var activity = new UpdateWorkflowStatusActivity
        {
            Id = "update-status-override",
            Status = new Input<string>("Returned"),
            SourceName = new Input<string?>("leave"),
            ObjectType = new Input<string?>("comp-off")
        };

        await using var scope = sp.CreateAsyncScope();
        var runner = scope.ServiceProvider.GetRequiredService<IWorkflowRunner>();
        var result = await runner.RunAsync(activity, new RunWorkflowOptions
        {
            CorrelationId = "CO-2026120009",
            Input = new Dictionary<string, object>
            {
                [WorkflowInputKeys.SourceName] = "people",
                [WorkflowInputKeys.ObjectType] = "leave-request"
            }
        });

        result.WorkflowState.Status.ShouldBe(WorkflowStatus.Finished);
        result.WorkflowState.Incidents.Select(i => i.Message).ShouldBeEmpty();
        published.ShouldNotBeNull();
        published.SourceName.ShouldBe("leave");
        published.ObjectType.ShouldBe("comp-off");
        published.Channel.ShouldBe("UpdateWfStatus:leave:comp-off");
        published.Status.ShouldBe("Returned");
        published.CorrelationId.ShouldBe("CO-2026120009");
    }

    [Fact]
    public async Task AddWorkflowStatusConsumer_Should_Support_Multiple_Consumers_On_Same_Channel_And_Isolate_Others()
    {
        var recorder = new SharedEventRecorder();

        var services = new ServiceCollection();
        services.AddLogging();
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
            TenantId: "tenant-1",
            CorrelationId: "LV-2026120001",
            Source: "Workflows",
            SourceName: "people",
            ObjectType: "leave-request",
            WorkflowDefinitionId: "wf-leave",
            WorkflowInstanceId: "inst-1",
            Status: "Cancelled");

        await eventBus.PublishAsync(statusEvent);

        recorder.Calls.ShouldBe(["LeaveConsumerOne:Cancelled", "LeaveConsumerTwo:Cancelled"]);
    }

    [Fact]
    public async Task WorkflowStatusChannelRouter_Should_Not_Throw_When_No_Consumers_Registered()
    {
        var services = new ServiceCollection();
        services.AddLogging();
        await using var sp = services.BuildServiceProvider();

        var router = new WorkflowStatusChannelRouter(sp, NullLogger<WorkflowStatusChannelRouter>.Instance);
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

        await Should.NotThrowAsync(() => router.HandleAsync(statusEvent));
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

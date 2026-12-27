using Elsa.Extensions;
using Elsa.Workflows;
using Elsa.Workflows.Activities;
using Elsa.Workflows.Management;
using Elsa.Workflows.Management.Extensions;
using Elsa.Workflows.Memory;
using Elsa.Workflows.Models;
using Finbuckle.MultiTenant;
using Finbuckle.MultiTenant.Abstractions;
using FSH.Framework.Core.Context;
using FSH.Framework.Eventing;
using FSH.Framework.Eventing.Abstractions;
using FSH.Framework.Eventing.InMemory;
using Villsource.BuzMag.Workflows.Events;
using FSH.Framework.Shared.Multitenancy;
using FSH.Framework.Shared.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using NSubstitute;
using Shouldly;
using Villsource.BuzMag.Workflows.Activities;
using Villsource.BuzMag.Workflows.Contracts.Events;
using Villsource.BuzMag.Workflows.Contracts.Services;
using Villsource.BuzMag.Workflows.Contracts.v1.Tasks;
using Villsource.BuzMag.Workflows.Contracts.v1.UserActions;
using Villsource.BuzMag.Workflows.Data;
using Villsource.BuzMag.Workflows.Features.v1.Tasks;
using Villsource.BuzMag.Workflows.Features.v1.UserActions;
using Villsource.BuzMag.Workflows.Services;
using Xunit;

namespace Villsource.BuzMag.Workflows.Tests;

public sealed class WorkflowTaskTests
{
    [Theory]
    [InlineData("Approved")]
    [InlineData("Rejected")]
    public async Task Update_object_status_persists_the_published_value_across_a_user_action(string outcome)
    {
        Guid owner = Guid.NewGuid();
        var user = Substitute.For<ICurrentUser>();
        user.GetUserId().Returns(owner);
        await using var provider = BuildProvider(user);
        await using var scope = provider.CreateAsyncScope();
        var sp = scope.ServiceProvider;
        await sp.GetRequiredService<IActivityRegistryPopulator>().PopulateRegistryAsync();
        string definitionId = Guid.NewGuid().ToString("N");
        var publisher = sp.GetRequiredService<IWorkflowDefinitionPublisher>();
        var definition = await publisher.NewAsync(new Workflow
        {
            Identity = new WorkflowIdentity(definitionId, 1, Guid.NewGuid().ToString("N")),
            Root = new Sequence
            {
                Activities =
                [
                    new UpdateObjectStatusActivity { Id = "submit", Status = new("Submitted") },
                    Branch("review", owner),
                    new UpdateObjectStatusActivity { Id = "decision", Status = new(outcome) }
                ]
            }
        });
        definition.DefinitionId = definitionId;
        definition.Name = "Status " + definitionId;
        await publisher.PublishAsync(definition);
        var service = sp.GetRequiredService<IWorkflowExecutionService>();
        var started = await service.StartWorkflowAsync(new StartWorkflowRequest(definitionId, "doc", "Request", "Leave"));
        started.Succeeded.ShouldBeTrue(started.ErrorMessage);
        string instance = started.WorkflowInstanceId!;
        var sync = sp.GetRequiredService<WorkflowTaskSync>();
        await sync.RunAsync();
        var lists = sp.GetRequiredService<ListTasksQueryHandler>();
        var inbox = (await lists.Handle(new ListTasksQuery(true), default)).Items.Single();
        inbox.WorkflowStatus.ShouldBe("Submitted");
        inbox.Status.ShouldBe("Pending");

        var trigger = sp.GetRequiredService<TriggerUserActionCommandHandler>();
        (await trigger.Handle(new TriggerUserActionCommand(instance, "Approve", null, null), default))
            .Dispatched.ShouldBeTrue();
        await sync.RunAsync();
        var db = sp.GetRequiredService<WorkflowsDbContext>();
        var document = await db.Tasks.AsNoTracking().SingleAsync();
        document.Status.ShouldBe(outcome);
        var result = (await lists.Handle(new ListTasksQuery(false, "Completed"), default)).Items.Single();
        result.WorkflowStatus.ShouldBe(outcome);
        result.TaskId.ShouldBe(inbox.TaskId);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task Unassigned_document_is_cancelled_only_by_the_service(bool forceCancel)
    {
        var user = Substitute.For<ICurrentUser>();
        user.GetUserId().Returns(Guid.NewGuid());
        await using var provider = BuildProvider(user, Substitute.For<IEventBus>());
        await using var scope = provider.CreateAsyncScope();
        var sp = scope.ServiceProvider;
        await sp.GetRequiredService<IActivityRegistryPopulator>().PopulateRegistryAsync();
        string definitionId = Guid.NewGuid().ToString("N");
        var publisher = sp.GetRequiredService<IWorkflowDefinitionPublisher>();
        var definition = await publisher.NewAsync(new Workflow
        {
            Identity = new WorkflowIdentity(definitionId, 1, Guid.NewGuid().ToString("N")),
            Root = forceCancel ? new UserActionEvent { Id = "wait", Action = new("Approve") } : new Sequence()
        });
        definition.DefinitionId = definitionId;
        definition.Name = "Unassigned " + definitionId;
        await publisher.PublishAsync(definition);
        var service = sp.GetRequiredService<IWorkflowExecutionService>();
        var started = await service.StartWorkflowAsync(new StartWorkflowRequest(definitionId, "doc", "Request", "Leave"));
        started.Succeeded.ShouldBeTrue(started.ErrorMessage);
        await sp.GetRequiredService<WorkflowTaskSync>().RunAsync();
        (await service.CancelWorkflowAsync(started.WorkflowInstanceId!)).ShouldBe(forceCancel);
        var lists = sp.GetRequiredService<ListTasksQueryHandler>();
        var row = (await lists.Handle(new ListTasksQuery(false), default)).Items.Single();
        row.Status.ShouldBe(forceCancel ? "Cancelled" : "Pending");
        row.WorkflowStatus.ShouldBe(forceCancel ? "Cancelled" : null);
        row.AssignmentId.ShouldBeNull();
        row.ClosedAtUtc.HasValue.ShouldBe(forceCancel);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task Only_forced_cancellation_can_cancel_a_review(bool forceCancel)
    {
        Guid owner = Guid.NewGuid();
        Guid reviewer = Guid.NewGuid();
        Guid other = Guid.NewGuid();
        var user = Substitute.For<ICurrentUser>();
        user.GetUserId().Returns(owner);
        await using var provider = BuildProvider(user, Substitute.For<IEventBus>());
        await using var scope = provider.CreateAsyncScope();
        var sp = scope.ServiceProvider;
        await sp.GetRequiredService<IActivityRegistryPopulator>().PopulateRegistryAsync();
        string definitionId = Guid.NewGuid().ToString("N");
        var publisher = sp.GetRequiredService<IWorkflowDefinitionPublisher>();
        var definition = await publisher.NewAsync(new Workflow
        {
            Identity = new WorkflowIdentity(definitionId, 1, Guid.NewGuid().ToString("N")),
            Root = new Fork
            {
                JoinMode = ForkJoinMode.WaitAny,
                Branches = [Branch("first", reviewer), Branch("other", other)]
            }
        });
        definition.DefinitionId = definitionId;
        definition.Name = "First response " + definitionId;
        await publisher.PublishAsync(definition);
        var service = sp.GetRequiredService<IWorkflowExecutionService>();
        var started = await service.StartWorkflowAsync(new StartWorkflowRequest(definitionId, "doc", "Request", "Leave"));
        started.Succeeded.ShouldBeTrue(started.ErrorMessage);
        string instance = started.WorkflowInstanceId!;
        var sync = sp.GetRequiredService<WorkflowTaskSync>();
        await sync.RunAsync();
        if (forceCancel)
        {
            (await service.CancelWorkflowAsync(instance)).ShouldBeTrue();
        }
        else
        {
            user.GetUserId().Returns(reviewer);
            var trigger = sp.GetRequiredService<TriggerUserActionCommandHandler>();
            (await trigger.Handle(new TriggerUserActionCommand(instance, "Approve", null, null), default))
                .Dispatched.ShouldBeTrue();
        }
        await sync.RunAsync();
        await sync.RunAsync();
        (await service.CancelWorkflowAsync(instance)).ShouldBeFalse();
        var lists = sp.GetRequiredService<ListTasksQueryHandler>();
        user.GetUserId().Returns(other);
        (await lists.Handle(new ListTasksQuery(true), default)).TotalCount.ShouldBe(0);
        user.GetUserId().Returns(owner);
        var row = (await lists.Handle(new ListTasksQuery(false), default)).Items.Single();
        row.Status.ShouldBe(forceCancel ? "Cancelled" : "Completed");
        var db = sp.GetRequiredService<WorkflowsDbContext>();
        (await db.Tasks.AsNoTracking().SingleAsync()).CancelledAtUtc.HasValue.ShouldBe(forceCancel);
        (await db.Assignments.CountAsync(a => a.Status == "Cancelled")).ShouldBe(forceCancel ? 2 : 0);
        (await db.UserActionLogs.CountAsync(l => l.Kind == "Cancelled")).ShouldBe(forceCancel ? 3 : 0);
        if (!forceCancel) row.ActionTaken.ShouldBe("Approve");
    }

    [Fact]
    public async Task Standalone_notify_upserts_by_business_key_and_keeps_distinct_owners_separate()
    {
        await using var provider = BuildProvider(Substitute.For<ICurrentUser>(), Substitute.For<IEventBus>());
        await using var scope = provider.CreateAsyncScope();
        var sp = scope.ServiceProvider;
        await sp.GetRequiredService<IActivityRegistryPopulator>().PopulateRegistryAsync();
        var runner = sp.GetRequiredService<IWorkflowRunner>();
        var db = sp.GetRequiredService<WorkflowsDbContext>();
        Guid initiator = Guid.NewGuid();
        async Task AssignAsync(Guid owner, Guid reviewer, string title)
        {
            var workflow = new Workflow
            {
                Identity = new WorkflowIdentity("review", 1, "review-v1"),
                Root = new NotifyForAction
                {
                    Id = "assign", OwnerUserId = new(owner.ToString()), InitiatorUserId = new(initiator.ToString()),
                    SourceName = new("HR"), ObjectType = new("Leave"), DocumentId = new("42"),
                    AssigneeUserId = new(reviewer.ToString()), Title = new(title)
                }
            };
            var result = await runner.RunAsync(workflow, new global::Elsa.Workflows.Options.RunWorkflowOptions
            {
                CorrelationId = "leave:42"
            });
            result.WorkflowState.Incidents.Select(x => x.Message).ShouldBeEmpty();
        }

        Guid owner = Guid.NewGuid();
        Guid next = Guid.NewGuid();
        await AssignAsync(owner, Guid.NewGuid(), "First");
        Guid id = (await db.Tasks.AsNoTracking().SingleAsync()).Id;
        await AssignAsync(owner, next, "Second");
        var updated = await db.Tasks.AsNoTracking().SingleAsync();
        updated.Id.ShouldBe(id);
        updated.AssigneeUserId.ShouldBe(next);
        updated.Title.ShouldBe("Second");
        await AssignAsync(Guid.NewGuid(), next, "Another owner");
        (await db.Tasks.CountAsync()).ShouldBe(2);
    }

    [Fact]
    public async Task Later_review_updates_the_document_and_preserves_the_previous_decision()
    {
        Guid owner = Guid.NewGuid();
        Guid reviewer = Guid.NewGuid();
        Guid next = Guid.NewGuid();
        var user = Substitute.For<ICurrentUser>();
        user.GetUserId().Returns(owner);
        await using var provider = BuildProvider(user, Substitute.For<IEventBus>());
        await using var scope = provider.CreateAsyncScope();
        var sp = scope.ServiceProvider;
        await sp.GetRequiredService<IActivityRegistryPopulator>().PopulateRegistryAsync();
        string definitionId = Guid.NewGuid().ToString("N");
        var publisher = sp.GetRequiredService<IWorkflowDefinitionPublisher>();
        var definition = await publisher.NewAsync(new Workflow
        {
            Identity = new WorkflowIdentity(definitionId, 1, Guid.NewGuid().ToString("N")),
            Root = new Sequence { Activities = [Branch("first", reviewer), Branch("next", next)] }
        });
        definition.DefinitionId = definitionId;
        definition.Name = "Sequential " + definitionId;
        await publisher.PublishAsync(definition);
        var started = await sp.GetRequiredService<IWorkflowExecutionService>().StartWorkflowAsync(
            new StartWorkflowRequest(definitionId, "doc-1", "Request", "Leave",
                Context: new Dictionary<string, object?> { ["documentNumber"] = "LV-1" }));
        started.Succeeded.ShouldBeTrue(started.ErrorMessage);
        var sync = sp.GetRequiredService<WorkflowTaskSync>();
        await sync.RunAsync();
        var lists = sp.GetRequiredService<ListTasksQueryHandler>();
        var initial = (await lists.Handle(new ListTasksQuery(false), default)).Items.Single();
        initial.AssigneeUserId.ShouldBe(reviewer);
        user.GetUserId().Returns(reviewer);
        var trigger = sp.GetRequiredService<TriggerUserActionCommandHandler>();
        (await trigger.Handle(new TriggerUserActionCommand(initial.InstanceId, "Approve", null, null), default))
            .Dispatched.ShouldBeTrue();
        await sync.RunAsync();
        user.GetUserId().Returns(owner);
        var updated = (await lists.Handle(new ListTasksQuery(false), default)).Items.Single();
        updated.TaskId.ShouldBe(initial.TaskId);
        updated.AssignmentId.ShouldNotBe(initial.AssignmentId);
        updated.AssigneeUserId.ShouldBe(next);
        updated.DocumentNumber.ShouldBe("LV-1");
        var db = sp.GetRequiredService<WorkflowsDbContext>();
        (await db.Tasks.AsNoTracking().SingleAsync()).AssigneeUserId.ShouldBe(next);
        (await db.Assignments.AsNoTracking().SingleAsync(a => a.Id == initial.AssignmentId)).Status.ShouldBe("Completed");
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task Resolve_parallel_assignments_by_instance_actor_and_event(bool sameReviewer)
    {
        var owner = Guid.NewGuid();
        var first = Guid.NewGuid();
        var second = sameReviewer ? first : Guid.NewGuid();
        var user = Substitute.For<ICurrentUser>();
        user.GetUserId().Returns(owner);
        var bus = Substitute.For<IEventBus>();
        await using var provider = BuildProvider(user, bus);
        await using var scope = provider.CreateAsyncScope();
        var sp = scope.ServiceProvider;
        await sp.GetRequiredService<IActivityRegistryPopulator>().PopulateRegistryAsync();
        string definitionId = Guid.NewGuid().ToString("N");
        var workflow = new Workflow
        {
            Identity = new WorkflowIdentity(definitionId, 1, Guid.NewGuid().ToString("N")),
            Root = new Fork
            {
                JoinMode = ForkJoinMode.WaitAll,
                Branches = [Branch("finance", first), Branch("hr", second)]
            }
        };
        var publisher = sp.GetRequiredService<IWorkflowDefinitionPublisher>();
        var definition = await publisher.NewAsync(workflow);
        definition.DefinitionId = definitionId;
        definition.Name = "Review " + definitionId;
        await publisher.PublishAsync(definition);
        var started = await sp.GetRequiredService<IWorkflowExecutionService>()
            .StartWorkflowAsync(new StartWorkflowRequest(definitionId, "leave-123", "Request", "Leave"));
        started.Succeeded.ShouldBeTrue(started.ErrorMessage);
        string instance = started.WorkflowInstanceId!;
        var sync = sp.GetRequiredService<WorkflowTaskSync>();
        await sync.RunAsync();
        await sync.RunAsync();
        var lists = sp.GetRequiredService<ListTasksQueryHandler>();
        var actions = sp.GetRequiredService<ListUserActionsQueryHandler>();
        var trigger = sp.GetRequiredService<TriggerUserActionCommandHandler>();
        var command = new TriggerUserActionCommand(instance, "Approve", null, null);
        var db = sp.GetRequiredService<WorkflowsDbContext>();
        (await lists.Handle(new ListTasksQuery(false), default)).TotalCount.ShouldBe(1);
        var document = await db.Tasks.AsNoTracking().SingleAsync();
        document.AssigneeUserId.ShouldBeOneOf(first, second);
        document.Title.ShouldBe("Review leave");
        (await db.Assignments.CountAsync(a => a.DocumentTaskId == document.Id)).ShouldBe(2);
        (await db.UserActionLogs.CountAsync(l => l.Kind == "Created")).ShouldBe(1);
        await bus.Received(2).PublishAsync(Arg.Any<UserActionWorkflowWaited>(), Arg.Any<CancellationToken>());
        (await actions.Handle(new ListUserActionsQuery(instance), default)).ShouldBeEmpty();
        (await trigger.Handle(command, default)).Dispatched.ShouldBeFalse();

        user.GetUserId().Returns(first);
        (await actions.Handle(new ListUserActionsQuery(instance), default)).Single().EventName.ShouldBe("user-action:approve");
        (await trigger.Handle(command, default)).Dispatched.ShouldBe(!sameReviewer);
        if (sameReviewer)
        {
            (await db.Assignments.CountAsync(t => t.Status == "Pending")).ShouldBe(2);
            (await db.UserActionLogs.AnyAsync(l => l.Reason == "AmbiguousAssignment")).ShouldBeTrue();
            return;
        }

        (await trigger.Handle(command, default)).Dispatched.ShouldBeFalse();
        var completed = await db.Assignments.AsNoTracking().SingleAsync(t => t.Status == "Completed");
        completed.AssigneeUserId.ShouldBe(first);
        (await db.UserActionLogs.CountAsync(l => l.TaskId == completed.Id && l.Kind == "Succeeded")).ShouldBe(1);
        user.GetUserId().Returns(second);
        (await lists.Handle(new ListTasksQuery(true), default)).TotalCount.ShouldBe(1);
        (await trigger.Handle(command, default)).Dispatched.ShouldBeTrue();
        (await db.UserActionLogs.CountAsync(l => l.Kind == "Completed")).ShouldBe(2);
    }

    private static Sequence Branch(string name, Guid reviewer)
    {
        var variable = new Variable<string>(name, string.Empty) { Id = name };
        return new Sequence
        {
            Id = name + "-branch",
            Variables = [variable],
            Activities =
            [
                new NotifyForAction
                {
                    Id = name + "-assign",
                    AssigneeUserId = new(reviewer.ToString()), DocumentId = new("123"), Title = new("Review leave"),
                    TaskId = new(variable)
                },
                new UserActionEvent { Id = name + "-approve", TaskId = new(variable), Action = new("Approve") }
            ]
        };
    }

    internal static ServiceProvider BuildProvider(ICurrentUser user, IEventBus? bus = null)
    {
        var services = new ServiceCollection();
        services.AddLogging();
        services.AddHttpContextAccessor();
        services.AddElsa(elsa =>
        {
            elsa.UseWorkflowManagement();
            elsa.UseWorkflowRuntime();
        });
        services.AddActivitiesFrom<WorkflowsModule>();
        services.AddSingleton(user);
        if (bus is null)
        {
            services.AddSingleton<IEventTenantScope, NullEventTenantScope>();
            services.AddSingleton<IEventBus, InMemoryEventBus>();
            services.AddScoped<IIntegrationEventHandler<WorkflowStatusUpdatedIntegrationEvent>, WorkflowStatusChannelRouter>();
        }
        else
        {
            services.AddSingleton(bus);
        }
        AddTaskDatabase(services);
        services.AddScoped<IWorkflowExecutionService, WorkflowExecutionService>();
        services.AddScoped<WorkflowTaskSync>();
        services.AddScoped<ITaskActions, TaskActions>();
        services.AddScoped<ListTasksQueryHandler>();
        services.AddScoped<ListUserActionsQueryHandler>();
        services.AddScoped<TriggerUserActionCommandHandler>();
        return services.BuildServiceProvider();
    }

    internal static void AddTaskDatabase(IServiceCollection services)
    {
        services.AddSingleton<IHostEnvironment>(Substitute.For<IHostEnvironment>());
        services.AddSingleton<IMultiTenantContextAccessor<AppTenantInfo>>(new TenantAccessor());
        services.AddOptions<DatabaseOptions>();
        var dbName = Guid.NewGuid().ToString();
        services.AddDbContext<WorkflowsDbContext>(o => o.UseInMemoryDatabase(dbName));
    }

    private sealed class TenantAccessor : IMultiTenantContextAccessor<AppTenantInfo>
    {
        public IMultiTenantContext<AppTenantInfo> MultiTenantContext { get; } =
            new MultiTenantContext<AppTenantInfo>(new AppTenantInfo("one", "one"));

        IMultiTenantContext IMultiTenantContextAccessor.MultiTenantContext => MultiTenantContext;
    }
}

using Elsa.Workflows;
using Elsa.Workflows.Management;
using Elsa.Workflows.Management.Entities;
using Elsa.Workflows.Management.Extensions;
using Elsa.Workflows.Management.Filters;
using Finbuckle.MultiTenant.Abstractions;
using FSH.Framework.Core.Context;
using FSH.Framework.Mailing;
using FSH.Framework.Mailing.Services;
using FSH.Framework.Shared.Multitenancy;
using FSH.Modules.Identity.Contracts.DTOs;
using FSH.Modules.Identity.Contracts.Services;
using Hangfire;
using Hangfire.Common;
using Hangfire.States;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging.Abstractions;
using NSubstitute;
using Shouldly;
using Villsource.BuzMag.Workflows.Activities;
using Villsource.BuzMag.Workflows.Contracts.Events;
using Villsource.BuzMag.Workflows.Data;
using Villsource.BuzMag.Workflows.Domain.Tasks;
using Villsource.BuzMag.Workflows.Events;
using Villsource.BuzMag.Workflows.Jobs;
using Villsource.BuzMag.Workflows.Services;
using Xunit;

namespace Villsource.BuzMag.Workflows.Tests;

public sealed class AssignmentEmailTests : IAsyncLifetime
{
    private readonly ServiceProvider _provider = WorkflowTaskTests.BuildProvider(Substitute.For<ICurrentUser>());
    private readonly IWorkflowInstanceStore _instances = Substitute.For<IWorkflowInstanceStore>();
    private readonly IUserProfileService _profiles = Substitute.For<IUserProfileService>();
    private readonly IBackgroundJobClient _jobs = Substitute.For<IBackgroundJobClient>();
    private readonly IMailService _mail = Substitute.For<IMailService>();
    private readonly Guid _actor = Guid.NewGuid();
    private AsyncServiceScope _scope;
    private WorkflowsDbContext _db = null!;
    private WorkflowTaskAssignment _review = null!;
    private WorkflowInstance _instance = null!;
    private AssignmentEmailSender _sender = null!;

    public async Task InitializeAsync()
    {
        _scope = _provider.CreateAsyncScope();
        IServiceProvider services = _scope.ServiceProvider;
        _db = services.GetRequiredService<WorkflowsDbContext>();
        var document = new WorkflowTask
        {
            InstanceId = "instance", DefinitionId = "def", CorrelationId = "corr", SourceName = "Leave",
            ObjectType = "Request", DocumentId = "1", Title = "Leave & travel", OwnerUserId = Guid.NewGuid(),
            InitiatorUserId = Guid.NewGuid()
        };
        document.Observe("Running");
        _review = new WorkflowTaskAssignment
        {
            WorkflowTask = document, InstanceId = document.InstanceId, ActivityExecutionId = "review",
            AssigneeUserId = _actor, Message = "<review>", DocumentSnapshot = """{"secret":"private"}"""
        };
        _review.Ready();
        _db.WorkflowTaskAssignments.Add(_review);
        await _db.SaveChangesAsync();

        await services.GetRequiredService<IActivityRegistryPopulator>().PopulateRegistryAsync();
        var wait = new UserActionEvent { Id = "approve", TaskId = new(_review.Id.ToString()), Action = new("Approve") };
        var result = await services.GetRequiredService<IWorkflowRunner>()
            .RunAsync(wait, new global::Elsa.Workflows.Options.RunWorkflowOptions());
        _instance = new WorkflowInstance { Id = document.InstanceId, WorkflowState = result.WorkflowState, Status = WorkflowStatus.Running };
        _instances.FindAsync(Arg.Any<WorkflowInstanceFilter>(), Arg.Any<CancellationToken>()).Returns(_instance);
        _profiles.GetAsync(_actor.ToString(), Arg.Any<CancellationToken>())
            .Returns(new UserDto { Id = _actor.ToString(), Email = "actor@example.com", EmailConfirmed = true });
        _jobs.Create(Arg.Any<Job>(), Arg.Any<IState>()).Returns("job");
        _sender = new AssignmentEmailSender(_db, services.GetRequiredService<IMultiTenantContextAccessor<AppTenantInfo>>(),
            _instances, _profiles, _mail, _jobs, NullLogger<AssignmentEmailSender>.Instance);
    }

    public async Task DisposeAsync()
    {
        await _scope.DisposeAsync();
        await _provider.DisposeAsync();
    }

    private Task SendAsync() => _sender.SendAsync("one", _review.Id, _actor, default);

    [Fact]
    public async Task Event_queues_only_identifiers_in_the_matching_tenant()
    {
        var handler = new AssignmentEmailHandler(_jobs,
            _scope.ServiceProvider.GetRequiredService<IMultiTenantContextAccessor<AppTenantInfo>>());
        var notification = new UserActionWorkflowWaited(_review.Id, DateTime.UtcNow, "one", "corr", "Workflows",
            _review.InstanceId, _actor, "Leave", "message", null, "doc", _review.ReferenceId);
        await Should.ThrowAsync<InvalidOperationException>(() => handler.HandleAsync(notification with { TenantId = "two" }));
        await handler.HandleAsync(notification);
        _jobs.Received(1).Create(Arg.Is<Job>(j => j.Type == typeof(AssignmentEmailJob) &&
            j.Args.Count == 4 && (string)j.Args[0] == "one" && (Guid)j.Args[1] == _review.Id &&
            (Guid)j.Args[2] == _actor), Arg.Any<EnqueuedState>());
    }

    [Fact]
    public async Task Failed_attempt_can_retry_and_success_suppresses_replay()
    {
        _mail.SendAsync(Arg.Any<MailRequest>(), Arg.Any<CancellationToken>())
            .Returns(Task.FromException(new TimeoutException()), Task.CompletedTask);
        await Should.ThrowAsync<TimeoutException>(SendAsync);
        _db.ChangeTracker.Clear();
        await SendAsync();
        _db.ChangeTracker.Clear();
        await SendAsync();
        await _mail.Received(2).SendAsync(Arg.Is<MailRequest>(m => m.To.Single() == "actor@example.com" &&
            m.Body!.Contains("Leave &amp; travel") && m.Body.Contains("&lt;review&gt;") &&
            !m.Body.Contains("private")), Arg.Any<CancellationToken>());
        var delivery = await _db.AssignmentEmails.SingleAsync();
        delivery.Attempts.ShouldBe(2);
        delivery.SentAtUtc.ShouldNotBeNull();
        (await _db.UserActionLogs.CountAsync()).ShouldBe(0);
    }

    [Fact]
    public async Task Replays_cannot_exceed_the_retry_budget()
    {
        _mail.SendAsync(Arg.Any<MailRequest>(), Arg.Any<CancellationToken>()).Returns(Task.FromException(new TimeoutException()));
        for (int attempt = 0; attempt < 4; attempt++)
        {
            await Should.ThrowAsync<TimeoutException>(SendAsync);
            _db.ChangeTracker.Clear();
        }
        await SendAsync();
        await _mail.Received(4).SendAsync(Arg.Any<MailRequest>(), Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Only_the_current_tenant_and_assignee_can_receive_mail()
    {
        await Should.ThrowAsync<InvalidOperationException>(() => _sender.SendAsync("two", _review.Id, _actor, default));
        await _sender.SendAsync("one", _review.Id, Guid.NewGuid(), default);
        _profiles.GetAsync(_actor.ToString(), Arg.Any<CancellationToken>()).Returns(new UserDto { IsActive = false, Email = "former@example.com" });
        await SendAsync();
        await _mail.DidNotReceiveWithAnyArgs().SendAsync(default!, default);
    }

    [Fact]
    public async Task Claim_defers_delivery_and_a_released_claim_becomes_actionable_again()
    {
        _review.Claim(Guid.NewGuid(), "Approve", _actor);
        await _db.SaveChangesAsync();
        await SendAsync();
        _jobs.Received(1).Create(Arg.Any<Job>(), Arg.Any<ScheduledState>());
        (await _db.AssignmentEmails.AnyAsync()).ShouldBeFalse();
        _review.Release();
        await _db.SaveChangesAsync();
        await SendAsync();
        await _mail.Received(1).SendAsync(Arg.Any<MailRequest>(), Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task A_claim_during_address_lookup_defers_the_send_without_counting_a_failure()
    {
        _profiles.GetAsync(_actor.ToString(), Arg.Any<CancellationToken>()).Returns(async _ =>
        {
            _review.Claim(Guid.NewGuid(), "Approve", _actor);
            await _db.SaveChangesAsync();
            return new UserDto { Id = _actor.ToString(), Email = "actor@example.com" };
        });

        await SendAsync();
        _jobs.Received(1).Create(Arg.Any<Job>(), Arg.Any<ScheduledState>());
        await _mail.DidNotReceiveWithAnyArgs().SendAsync(default!, default);
        (await _db.AssignmentEmails.AnyAsync()).ShouldBeFalse();
    }

    [Theory]
    [InlineData("completed")]
    [InlineData("cancelled")]
    [InlineData("superseded")]
    [InlineData("ended")]
    [InlineData("bookmark removed")]
    public async Task Closure_between_attempts_stops_delivery(string reason)
    {
        _mail.SendAsync(Arg.Any<MailRequest>(), Arg.Any<CancellationToken>()).Returns(Task.FromException(new TimeoutException()));
        await Should.ThrowAsync<TimeoutException>(SendAsync);
        switch (reason)
        {
            case "completed":
                _review.Claim(Guid.NewGuid(), "Approve", _actor);
                _review.Complete();
                break;
            case "cancelled":
                _review.Cancel("Cancelled");
                break;
            case "superseded":
                _review.RetireWait();
                break;
            case "ended":
                _instance.Status = WorkflowStatus.Finished;
                break;
            case "bookmark removed":
                _instance.WorkflowState.Bookmarks.Clear();
                break;
        }
        await _db.SaveChangesAsync();
        await SendAsync();
        await _mail.Received(1).SendAsync(Arg.Any<MailRequest>(), Arg.Any<CancellationToken>());
    }
}

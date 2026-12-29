using Elsa.Common.Multitenancy;
using Elsa.Workflows.Activities;
using Elsa.Workflows.Management;
using Elsa.Workflows.Management.Extensions;
using Elsa.Workflows.Memory;
using Elsa.Workflows.Models;
using Finbuckle.MultiTenant;
using Finbuckle.MultiTenant.Abstractions;
using FSH.Framework.Mailing.Services;
using FSH.Framework.Shared.Multitenancy;
using FSH.Modules.Identity.Domain;
using FSH.Modules.Notifications.Data;
using Integration.Tests.Infrastructure;
using Microsoft.AspNetCore.Identity;
using Villsource.BuzMag.Workflows.Activities;
using Villsource.BuzMag.Workflows.Contracts.Constants;
using Villsource.BuzMag.Workflows.Contracts.Services;
using Villsource.BuzMag.Workflows.Data;
using Villsource.BuzMag.Workflows.Jobs;
using Villsource.BuzMag.Workflows.Services;

namespace Integration.Tests.Tests.Workflows;

[Collection(FshCollectionDefinition.Name)]
public sealed class WorkflowAssignmentNotificationTests(FshWebApplicationFactory factory)
{
    [Fact]
    public async Task Actionable_review_creates_one_inbox_item_and_one_email_even_on_job_replay()
    {
        using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(60));
        CancellationToken ct = timeout.Token;
        await using var scope = factory.Services.CreateAsyncScope();
        var services = scope.ServiceProvider;
        var tenant = await services.GetRequiredService<IMultiTenantStore<AppTenantInfo>>().GetAsync(TestConstants.RootTenantId);
        tenant.ShouldNotBeNull();
        services.GetRequiredService<IMultiTenantContextSetter>().MultiTenantContext = new MultiTenantContext<AppTenantInfo>(tenant);
        await using var elsa = services.GetRequiredService<ITenantScopeFactory>().CreateScope(
            new Tenant { Id = tenant.Id, Name = tenant.Name ?? tenant.Id });
        var sp = elsa.ServiceProvider;
        var mail = sp.GetRequiredService<IMailService>().ShouldBeOfType<NoOpMailService>();
        var actor = await sp.GetRequiredService<UserManager<FshUser>>().FindByEmailAsync(TestConstants.RootAdminEmail);
        actor.ShouldNotBeNull();
        string key = Guid.NewGuid().ToString("N");
        var variable = new Variable<string>("review", string.Empty) { Id = "review" };
        var publisher = sp.GetRequiredService<IWorkflowDefinitionPublisher>();
        var definition = await publisher.NewAsync(new Workflow
        {
            Identity = new WorkflowIdentity(key, 1, Guid.NewGuid().ToString("N")),
            Root = new Sequence
            {
                Variables = [variable],
                Activities =
                [
                    new NotifyForAction { Id = "assign", AssigneeUserId = new(actor.Id), Title = new(key), TaskId = new(variable) },
                    new UserActionEvent { Id = "approve", TaskId = new(variable), Action = new("Approve") }
                ]
            }
        });
        definition.DefinitionId = key;
        definition.Name = "Email review " + key;
        await publisher.PublishAsync(definition);
        var execution = sp.GetRequiredService<IWorkflowExecutionService>();
        var result = await execution.StartWorkflowAsync(new StartWorkflowRequest(key, key, "Request", "Leave",
            new Dictionary<string, object?> { [WorkflowTaskContextKeys.InitiatorUserId] = actor.Id }), ct);
        result.Succeeded.ShouldBeTrue(result.ErrorMessage);

        var sync = sp.GetRequiredService<WorkflowTaskSync>();
        await sync.RunAsync(ct);
        var db = sp.GetRequiredService<WorkflowsDbContext>();
        var review = await db.WorkflowTaskAssignments.AsNoTracking()
            .SingleAsync(a => a.InstanceId == result.WorkflowInstanceId, ct);
        review.NotifiedAtUtc.ShouldNotBeNull();
        var inbox = sp.GetRequiredService<NotificationsDbContext>();
        (await inbox.Notifications.CountAsync(n => n.Title == key && n.UserId == actor.Id, ct)).ShouldBe(1);

        // The test mail service captures the message before the job commits its receipt.
        while (!await db.Database.SqlQuery<int>($"""
            SELECT 1 AS "Value" FROM workflows."AssignmentEmailDeliveries"
            WHERE "TenantId" = {tenant.Id} AND "AssignmentId" = {review.Id} AND "SentAtUtc" IS NOT NULL
            """).AnyAsync(ct))
        {
            await Task.Delay(200, ct);
        }

        var job = ActivatorUtilities.CreateInstance<AssignmentEmailJob>(services);
        await job.SendAsync(tenant.Id, review.Id, Guid.Parse(actor.Id), ct);
        var sent = mail.Sent.Single(m => m.Body?.Contains(review.ReferenceId, StringComparison.Ordinal) == true);
        sent.To.Single().ShouldBe(actor.Email);
        await execution.CancelWorkflowAsync(result.WorkflowInstanceId!, ct);
    }
}

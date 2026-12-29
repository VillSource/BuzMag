using Finbuckle.MultiTenant;
using Finbuckle.MultiTenant.Abstractions;
using FSH.Framework.Core.Context;
using FSH.Framework.Shared.Multitenancy;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Options;
using Testcontainers.PostgreSql;
using Villsource.BuzMag.Workflows.Contracts.v1.Tasks;
using Villsource.BuzMag.Workflows.Data;
using Villsource.BuzMag.Workflows.Features.v1.Tasks.Queries;

namespace Integration.Tests.Tests.Workflows;

public sealed class WorkflowMigrationTests
{
    [Fact]
    public async Task Upgrade_preserves_existing_assignments_and_backfills_tenant_scoped_references()
    {
        await using var postgres = new PostgreSqlBuilder("postgres:17-alpine").Build();
        using var timeout = new CancellationTokenSource(TimeSpan.FromMinutes(2));
        CancellationToken ct = timeout.Token;
        await postgres.StartAsync(ct);
        using var host = Host.CreateApplicationBuilder().Build();
        var options = new DbContextOptionsBuilder<WorkflowsDbContext>()
            .UseNpgsql(postgres.GetConnectionString(), p => p.MigrationsAssembly("Villsource.BuzMag.Migrations.PostgreSQL"))
            .Options;
        await using var db = new WorkflowsDbContext(new TenantAccessor(), options,
            Options.Create(new DatabaseOptions()), host.Services.GetRequiredService<IHostEnvironment>());
        await db.Database.MigrateAsync("20261227052200_SaveWorkflowDocumentStatus", ct);
        await db.Database.ExecuteSqlRawAsync("""
            INSERT INTO workflows."Tasks" ("Id","TenantId","InstanceId","DefinitionId","WorkflowVersion","CorrelationId",
                "SourceName","ObjectType","OwnerUserId","InitiatorUserId","DocumentId","Title","CreatedAtUtc")
            SELECT gen_random_uuid(), tenant, 'wf', 'def', 1, 'corr', 'Leave', 'Request',
                gen_random_uuid(), gen_random_uuid(), 'doc', 'Review', now()
            FROM (VALUES ('one'),('two')) AS tenants(tenant);

            INSERT INTO workflows."TaskAssignments" ("Id","DocumentTaskId","TenantId","InstanceId","ActivityExecutionId",
                "DefinitionId","WorkflowVersion","CorrelationId","SourceName","ObjectType","DocumentId","Title",
                "OwnerUserId","InitiatorUserId","AssigneeUserId","CreatedAtUtc","Status","Revision","ClosedAtUtc")
            SELECT gen_random_uuid(), "Id","TenantId","InstanceId", step::text,"DefinitionId",1,"CorrelationId",
                "SourceName","ObjectType","DocumentId",CASE WHEN step = 2 THEN 'Second review' ELSE "Title" END,
                "OwnerUserId","InitiatorUserId","OwnerUserId",now(),
                'Pending',0, CASE WHEN step = 2 THEN now() END
            FROM workflows."Tasks" CROSS JOIN generate_series(1,2) AS step;

            CREATE SCHEMA notifications;
            CREATE TABLE notifications."Notifications" ("Id" uuid, "TenantId" text, "Type" text, "MetadataJson" jsonb);
            INSERT INTO notifications."Notifications"
            SELECT "Id","TenantId",'workflow.task',jsonb_build_object('taskId',"DocumentTaskId",'assignmentId',"Id")
            FROM workflows."TaskAssignments";
            """, ct);
        await db.Database.MigrateAsync(ct);
        var document = await db.WorkflowTasks.AsNoTracking().Include(t => t.Assignments).SingleAsync(ct);
        document.ReferenceId.Length.ShouldBe(11);
        var assignments = document.Assignments;
        assignments.Single(a => a.ActivityExecutionId == "1").TitleOverride.ShouldBeNull();
        assignments.Single(a => a.ActivityExecutionId == "2").TitleOverride.ShouldBe("Second review");
        assignments.All(a => a.DocumentIdOverride is null).ShouldBeTrue();
        assignments.Count.ShouldBe(2);
        assignments.All(a => a.WorkflowTaskId == document.Id && a.ReferenceId.Length == 11).ShouldBeTrue();
        assignments.Select(a => a.ReferenceId).Distinct().Count().ShouldBe(2);
        assignments.Count(a => a.Status == "Superseded").ShouldBe(1);
        (await db.Database.SqlQueryRaw<int>("""
            SELECT count(*)::int AS "Value" FROM notifications."Notifications" n
            JOIN workflows."WorkflowTaskAssignments" a ON n."Id" = a."Id"
            WHERE n."MetadataJson"->>'assignmentRefId' = a."ReferenceId"
                AND NOT (n."MetadataJson" ? 'taskId' OR n."MetadataJson" ? 'assignmentId')
            """).SingleAsync(ct)).ShouldBe(4);
        await db.Database.MigrateAsync(ct);
        (await db.WorkflowTasks.AsNoTracking().SingleAsync(ct)).ReferenceId.ShouldBe(document.ReferenceId);
        db.Database.HasPendingModelChanges().ShouldBeFalse();

        await db.Database.MigrateAsync("20261227061414_WorkflowReferencesAndLifecycles", ct);
        await db.Database.MigrateAsync(ct);
        var restored = await db.WorkflowTasks.AsNoTracking().Include(t => t.Assignments).SingleAsync(ct);
        restored.Id.ShouldBe(document.Id);
        restored.ReferenceId.ShouldBe(document.ReferenceId);
        restored.Assignments.Select(a => a.ReferenceId).Order().ShouldBe(assignments.Select(a => a.ReferenceId).Order());
        restored.Assignments.Single(a => a.ActivityExecutionId == "2").TitleOverride.ShouldBe("Second review");

        // Exercise both list projections against PostgreSQL after upgrading.
        await db.Database.ExecuteSqlRawAsync("""
            UPDATE workflows."WorkflowTasks" SET "ExecutionStatus" = 'Running';
            UPDATE workflows."WorkflowTaskAssignments" SET "ReadyAtUtc" = now() WHERE "Status" = 'Pending';
            """, ct);
        var lists = new ListTasksQueryHandler(db, new Reviewer(document.OwnerUserId));
        var submission = (await lists.Handle(new ListTasksQuery(false), ct)).Items.Single();
        var review = (await lists.Handle(new ListTasksQuery(true), ct)).Items.Single();
        submission.TaskRefId.ShouldBe(document.ReferenceId);
        submission.OpenReviewCount.ShouldBe(1);
        review.TaskRefId.ShouldBe(submission.TaskRefId);
        review.AssignmentRefId.ShouldBe(assignments.Single(a => a.Status == "Pending").ReferenceId);
        (await db.Database.SqlQueryRaw<int>("""
            SELECT count(*)::int AS "Value" FROM workflows."AssignmentEmailDeliveries"
            """).SingleAsync(ct)).ShouldBe(0);

        // Two reviewers' submissions must not both win the same revision.
        await using var other = new WorkflowsDbContext(new TenantAccessor(), options,
            Options.Create(new DatabaseOptions()), host.Services.GetRequiredService<IHostEnvironment>());
        var first = await db.WorkflowTaskAssignments.SingleAsync(a => a.Status == "Pending", ct);
        var second = await other.WorkflowTaskAssignments.SingleAsync(a => a.Id == first.Id, ct);
        db.Entry(first).Property(x => x.Revision).CurrentValue++;
        other.Entry(second).Property(x => x.Revision).CurrentValue++;
        await db.SaveChangesAsync(ct);
        await Should.ThrowAsync<DbUpdateConcurrencyException>(() => other.SaveChangesAsync(ct));
    }

    private sealed class Reviewer(Guid id) : ICurrentUser
    {
        public string? Name => null;
        public Guid GetUserId() => id;
        public string? GetUserEmail() => null;
        public string GetTenant() => "one";
        public bool IsAuthenticated() => true;
        public bool IsInRole(string role) => false;
        public IEnumerable<System.Security.Claims.Claim> GetUserClaims() => [];
    }

    private sealed class TenantAccessor : IMultiTenantContextAccessor<AppTenantInfo>
    {
        public IMultiTenantContext<AppTenantInfo> MultiTenantContext { get; } =
            new MultiTenantContext<AppTenantInfo>(new AppTenantInfo("one", "one"));

        IMultiTenantContext IMultiTenantContextAccessor.MultiTenantContext => MultiTenantContext;
    }
}

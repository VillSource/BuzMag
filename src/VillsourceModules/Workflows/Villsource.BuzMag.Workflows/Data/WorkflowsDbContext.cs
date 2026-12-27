using Finbuckle.MultiTenant.Abstractions;
using FSH.Framework.Persistence;
using FSH.Framework.Persistence.Context;
using FSH.Framework.Shared.Multitenancy;
using FSH.Framework.Shared.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Options;
using Npgsql;

namespace Villsource.BuzMag.Workflows.Data;

public sealed class WorkflowsDbContext(
    IMultiTenantContextAccessor<AppTenantInfo> tenant,
    DbContextOptions<WorkflowsDbContext> options,
    IOptions<DatabaseOptions> settings,
    IHostEnvironment environment) : BaseDbContext(tenant, options, settings, environment)
{
    public DbSet<WorkflowDocumentTask> Tasks => Set<WorkflowDocumentTask>();
    public DbSet<WorkflowTask> Assignments => Set<WorkflowTask>();
    internal IQueryable<WorkflowDocumentTask> Documents(Guid owner, Guid initiator, string correlation, string source, string type) =>
        Tasks.Where(t => t.OwnerUserId == owner && t.InitiatorUserId == initiator &&
            t.CorrelationId == correlation && t.SourceName == source && t.ObjectType == type);

    internal async Task<bool> TryInsertDocumentAsync(WorkflowDocumentTask document, CancellationToken ct)
    {
        var created = document.Log("Created");
        Tasks.Add(document);
        UserActionLogs.Add(created);
        try
        {
            await SaveChangesAsync(ct).ConfigureAwait(false);
            return true;
        }
        catch (DbUpdateException ex) when (ex.InnerException is PostgresException
            { SqlState: PostgresErrorCodes.UniqueViolation, ConstraintName: "UX_Tasks_Document" })
        {
            Entry(created).State = EntityState.Detached;
            Entry(document).State = EntityState.Detached;
            return false;
        }
    }

    public DbSet<UserActionLog> UserActionLogs => Set<UserActionLog>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        ArgumentNullException.ThrowIfNull(modelBuilder);
        modelBuilder.HasDefaultSchema("workflows");
        var task = modelBuilder.Entity<WorkflowTask>();
        task.ToTable("TaskAssignments");
        task.HasOne<WorkflowDocumentTask>().WithMany().HasForeignKey(t => t.DocumentTaskId).OnDelete(DeleteBehavior.Restrict);
        var document = modelBuilder.Entity<WorkflowDocumentTask>();
        document.ToTable("Tasks");
        document.Property<string>("TenantId").HasMaxLength(64);
        document.Property(t => t.DocumentSnapshot).HasColumnType("jsonb");
        document.Property(t => t.CancelledAtUtc).IsConcurrencyToken();
        document.HasIndex("TenantId", "OwnerUserId", "InitiatorUserId", "CorrelationId", "SourceName", "ObjectType")
            .IsUnique().HasDatabaseName("UX_Tasks_Document");
        document.HasIndex("TenantId", "InstanceId");
        document.HasIndex("TenantId", "InitiatorUserId", "CreatedAtUtc");
        task.Property(x => x.DocumentSnapshot).HasColumnType("jsonb");
        task.Property(x => x.Revision).IsConcurrencyToken();
        task.Property<string>("TenantId").HasMaxLength(64);
        task.HasIndex("TenantId", "InstanceId", "ActivityExecutionId").IsUnique();
        task.HasIndex("TenantId", "AssigneeUserId", "Status", "CreatedAtUtc");
        task.HasIndex("TenantId", "OwnerUserId", "CreatedAtUtc");
        task.HasIndex("TenantId", "InitiatorUserId", "CreatedAtUtc");
        task.HasIndex("TenantId", "SourceName", "ObjectType", "DocumentId");
        task.HasIndex("TenantId", "Status", "Id");

        var audit = modelBuilder.Entity<UserActionLog>();
        audit.ToTable("UserActionLogs");
        audit.Property<string>("TenantId").HasMaxLength(64);
        audit.HasIndex("TenantId", "TaskId", "OccurredAtUtc");
        audit.HasIndex("TenantId", "InstanceId", "OccurredAtUtc");
        audit.HasIndex("TenantId", "ActorId", "OccurredAtUtc");
        audit.HasIndex("TenantId", "AttemptId");
        base.OnModelCreating(modelBuilder);
    }
}

public sealed class WorkflowsDbInitializer(WorkflowsDbContext db) : IDbInitializer
{
    public Task MigrateAsync(CancellationToken cancellationToken) => db.Database.MigrateAsync(cancellationToken);
    public Task SeedAsync(CancellationToken cancellationToken) => Task.CompletedTask;
}

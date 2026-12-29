using Finbuckle.MultiTenant.Abstractions;
using FSH.Framework.Persistence.Context;
using FSH.Framework.Shared.Multitenancy;
using FSH.Framework.Shared.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Options;
using Npgsql;
using Villsource.BuzMag.Workflows.Domain.Tasks;

namespace Villsource.BuzMag.Workflows.Data;

public sealed class WorkflowsDbContext(
    IMultiTenantContextAccessor<AppTenantInfo> tenant,
    DbContextOptions<WorkflowsDbContext> options,
    IOptions<DatabaseOptions> settings,
    IHostEnvironment environment) : BaseDbContext(tenant, options, settings, environment)
{
    public const string Schema = "workflows";

    public DbSet<WorkflowTask> WorkflowTasks => Set<WorkflowTask>();
    public DbSet<WorkflowTaskAssignment> WorkflowTaskAssignments => Set<WorkflowTaskAssignment>();
    internal DbSet<AssignmentEmailDelivery> AssignmentEmails => Set<AssignmentEmailDelivery>();
    public DbSet<StatusDelivery> StatusDeliveries => Set<StatusDelivery>();
    public DbSet<UserActionLog> UserActionLogs => Set<UserActionLog>();

    internal IQueryable<WorkflowTask> Documents(Guid owner, Guid initiator, string correlation, string source, string type) =>
        WorkflowTasks.Where(t => t.OwnerUserId == owner && t.InitiatorUserId == initiator &&
            t.CorrelationId == correlation && t.SourceName == source && t.ObjectType == type);

    internal async Task<bool> TryInsertDocumentAsync(WorkflowTask document, CancellationToken ct)
    {
        var created = document.Log("Created");
        WorkflowTasks.Add(document);
        UserActionLogs.Add(created);
        try
        {
            await SaveChangesAsync(ct).ConfigureAwait(false);
            return true;
        }
        catch (DbUpdateException ex) when (ex.InnerException is PostgresException
            { SqlState: PostgresErrorCodes.UniqueViolation, ConstraintName: "UX_WorkflowTasks_Document" })
        {
            Entry(created).State = EntityState.Detached;
            Entry(document).State = EntityState.Detached;
            return false;
        }
    }

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        ArgumentNullException.ThrowIfNull(modelBuilder);
        modelBuilder.HasDefaultSchema(Schema);
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(WorkflowsDbContext).Assembly);
        base.OnModelCreating(modelBuilder);
    }
}

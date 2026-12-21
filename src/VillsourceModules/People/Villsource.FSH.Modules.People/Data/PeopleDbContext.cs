using Finbuckle.MultiTenant.Abstractions;
using FSH.Framework.Persistence.Context;
using FSH.Framework.Shared.Multitenancy;
using FSH.Framework.Shared.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Options;
using Villsource.FSH.Modules.People.Domain.CostAllocations;
using Villsource.FSH.Modules.People.Domain.Persons;
using Villsource.FSH.Modules.People.Domain.PositionAssignments;
using Villsource.FSH.Modules.People.Domain.Transactions;
using Villsource.FSH.Modules.People.Domain.WorkRelationships;

namespace Villsource.FSH.Modules.People.Data;

public sealed class PeopleDbContext(
    IMultiTenantContextAccessor<AppTenantInfo> multiTenantContextAccessor,
    DbContextOptions<PeopleDbContext> options,
    IOptions<DatabaseOptions> settings,
    IHostEnvironment environment)
    : BaseDbContext(multiTenantContextAccessor, options, settings, environment)
{
    public const string Schema = "people";

    public DbSet<Person> Persons => Set<Person>();
    public DbSet<PersonNameHistory> PersonNameHistories => Set<PersonNameHistory>();
    public DbSet<PersonIdentification> PersonIdentifications => Set<PersonIdentification>();
    public DbSet<EmergencyContact> EmergencyContacts => Set<EmergencyContact>();

    public DbSet<WorkRelationship> WorkRelationships => Set<WorkRelationship>();
    public DbSet<WorkRelationshipPeriod> WorkRelationshipPeriods => Set<WorkRelationshipPeriod>();

    public DbSet<PositionAssignment> PositionAssignments => Set<PositionAssignment>();

    public DbSet<CostAllocationSchedule> CostAllocationSchedules => Set<CostAllocationSchedule>();
    public DbSet<CostAllocationLine> CostAllocationLines => Set<CostAllocationLine>();

    public DbSet<WorkforceTransaction> WorkforceTransactions => Set<WorkforceTransaction>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        ArgumentNullException.ThrowIfNull(modelBuilder);
        modelBuilder.HasDefaultSchema(Schema);
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(PeopleDbContext).Assembly);
        // Must run LAST so BaseDbContext applies tenant isolation across all configured entities.
        base.OnModelCreating(modelBuilder);
    }
}

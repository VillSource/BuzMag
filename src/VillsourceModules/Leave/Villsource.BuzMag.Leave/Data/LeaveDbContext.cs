using Finbuckle.MultiTenant.Abstractions;
using FSH.Framework.Persistence.Context;
using FSH.Framework.Shared.Multitenancy;
using FSH.Framework.Shared.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Options;
using Villsource.BuzMag.Leave.Domain;
using Villsource.BuzMag.Leave.Domain.Identifiers;
using Villsource.BuzMag.Leave.Domain.LeaveBalances;
using Villsource.BuzMag.Leave.Domain.LeavePolicies;
using Villsource.BuzMag.Leave.Domain.LeaveTypes;
using Villsource.BuzMag.Leave.Domain.Requests;
using Villsource.BuzMag.Leave.Domain.ValueObjects;
using Villsource.BuzMag.Leave.Domain.Workflows;
using Villsource.Tool.UniqueKey;

namespace Villsource.BuzMag.Leave.Data;

public sealed class LeaveDbContext(
    IMultiTenantContextAccessor<AppTenantInfo> multiTenantContextAccessor,
    DbContextOptions<LeaveDbContext> options,
    IOptions<DatabaseOptions> settings,
    IHostEnvironment environment)
    : BaseDbContext(multiTenantContextAccessor, options, settings, environment)
{
    public const string Schema = "leave";

    public DbSet<LeaveType> LeaveTypes => Set<LeaveType>();
    public DbSet<LeavePolicy> LeavePolicies => Set<LeavePolicy>();
    public DbSet<LeaveEntitlementRule> LeaveEntitlementRules => Set<LeaveEntitlementRule>();
    public DbSet<LeaveBalance> LeaveBalances => Set<LeaveBalance>();
    public DbSet<LeaveLedgerEntry> LeaveLedgerEntries => Set<LeaveLedgerEntry>();
    public DbSet<LeaveRequest> LeaveRequests => Set<LeaveRequest>();
    public DbSet<LeaveRequestDay> LeaveRequestDays => Set<LeaveRequestDay>();
    public DbSet<LeaveWorkflowBinding> LeaveWorkflowBindings => Set<LeaveWorkflowBinding>();
    public DbSet<LeaveWorkflowExecution> LeaveWorkflowExecutions => Set<LeaveWorkflowExecution>();

    protected override void ConfigureConventions(ModelConfigurationBuilder configurationBuilder)
    {
        ArgumentNullException.ThrowIfNull(configurationBuilder);
        base.ConfigureConventions(configurationBuilder);

        configurationBuilder.RegisterAllInLeaveVogenEfCoreConverters();

        ConfigureRefIdConventions(configurationBuilder);
        ConfigureScalarValueObjectConventions(configurationBuilder);
    }

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        ArgumentNullException.ThrowIfNull(modelBuilder);
        modelBuilder.HasDefaultSchema(Schema);
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(LeaveDbContext).Assembly);
        // Must run LAST so BaseDbContext applies tenant isolation across all configured entities.
        base.OnModelCreating(modelBuilder);
    }

    private static void ConfigureRefIdConventions(ModelConfigurationBuilder builder)
    {
        builder.Properties<LeaveTypeRefId>().HaveMaxLength(VillsourceId.KeySizes);
        builder.Properties<LeavePolicyRefId>().HaveMaxLength(VillsourceId.KeySizes);
        builder.Properties<LeaveBalanceRefId>().HaveMaxLength(VillsourceId.KeySizes);
        builder.Properties<LeaveLedgerEntryRefId>().HaveMaxLength(VillsourceId.KeySizes);
        builder.Properties<LeaveRequestRefId>().HaveMaxLength(VillsourceId.KeySizes);
        builder.Properties<LeaveWorkflowBindingRefId>().HaveMaxLength(VillsourceId.KeySizes);
        builder.Properties<LeaveWorkflowExecutionRefId>().HaveMaxLength(VillsourceId.KeySizes);

        builder.Properties<EmployeeRefId>().HaveMaxLength(LeaveRules.MaxRefIdLength);
        builder.Properties<BranchRefId>().HaveMaxLength(LeaveRules.MaxRefIdLength);
        builder.Properties<ShiftDefinitionRefId>().HaveMaxLength(LeaveRules.MaxRefIdLength);
    }

    private static void ConfigureScalarValueObjectConventions(ModelConfigurationBuilder builder)
    {
        builder.Properties<LeaveCode>().HaveMaxLength(LeaveRules.MaxCodeLength);
        builder.Properties<LeaveRequestNo>().HaveMaxLength(LeaveRules.MaxRequestNoLength);
        builder.Properties<WorkflowTriggerKey>().HaveMaxLength(LeaveRules.MaxTriggerKeyLength);
        builder.Properties<WorkflowDefinitionKey>().HaveMaxLength(LeaveRules.MaxWorkflowDefinitionIdLength);
        builder.Properties<WorkflowInstanceKey>().HaveMaxLength(LeaveRules.MaxWorkflowInstanceIdLength);

        builder.Properties<LeaveUnits>().HavePrecision(10, 4);
        builder.Properties<SignedLeaveUnits>().HavePrecision(10, 4);
        builder.Properties<RequestedHours>().HavePrecision(10, 4);
    }
}

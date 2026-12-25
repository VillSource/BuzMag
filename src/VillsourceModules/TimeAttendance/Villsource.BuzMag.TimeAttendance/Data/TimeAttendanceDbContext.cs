using Finbuckle.MultiTenant.Abstractions;
using FSH.Framework.Persistence.Context;
using FSH.Framework.Shared.Multitenancy;
using FSH.Framework.Shared.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Options;
using Villsource.BuzMag.TimeAttendance.Domain.Assignments;
using Villsource.BuzMag.TimeAttendance.Domain.Roster;
using Villsource.BuzMag.TimeAttendance.Domain.Schedules;
using Villsource.BuzMag.TimeAttendance.Domain.Shifts;

namespace Villsource.BuzMag.TimeAttendance.Data;

public sealed class TimeAttendanceDbContext(
    IMultiTenantContextAccessor<AppTenantInfo> multiTenantContextAccessor,
    DbContextOptions<TimeAttendanceDbContext> options,
    IOptions<DatabaseOptions> settings,
    IHostEnvironment environment)
    : BaseDbContext(multiTenantContextAccessor, options, settings, environment)
{
    public const string Schema = "timeattendance";

    public DbSet<ShiftDefinition> ShiftDefinitions => Set<ShiftDefinition>();
    public DbSet<WorkScheduleTemplate> WorkScheduleTemplates => Set<WorkScheduleTemplate>();
    public DbSet<WorkSchedulePatternDay> WorkSchedulePatternDays => Set<WorkSchedulePatternDay>();
    public DbSet<EmployeeScheduleAssignment> EmployeeScheduleAssignments => Set<EmployeeScheduleAssignment>();
    public DbSet<ShiftRosterEntry> ShiftRosterEntries => Set<ShiftRosterEntry>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        ArgumentNullException.ThrowIfNull(modelBuilder);
        modelBuilder.HasDefaultSchema(Schema);
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(TimeAttendanceDbContext).Assembly);
        // Must run LAST so BaseDbContext applies tenant isolation across all configured entities.
        base.OnModelCreating(modelBuilder);
    }
}

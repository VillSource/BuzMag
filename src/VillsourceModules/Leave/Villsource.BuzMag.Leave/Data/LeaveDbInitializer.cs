using FSH.Framework.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Villsource.BuzMag.Leave.Contracts.Constants;
using Villsource.BuzMag.Leave.Domain.LeavePolicies;
using Villsource.BuzMag.Leave.Domain.LeaveTypes;

namespace Villsource.BuzMag.Leave.Data;

public sealed partial class LeaveDbInitializer(
    LeaveDbContext dbContext,
    ILogger<LeaveDbInitializer> logger) : IDbInitializer
{
    public async Task MigrateAsync(CancellationToken cancellationToken)
    {
        if ((await dbContext.Database.GetPendingMigrationsAsync(cancellationToken).ConfigureAwait(false)).Any())
        {
            await dbContext.Database.MigrateAsync(cancellationToken).ConfigureAwait(false);
            LogMigrationsApplied();
        }
    }

    public async Task SeedAsync(CancellationToken cancellationToken)
    {
        var existingLeaveTypes = await dbContext.LeaveTypes
            .IgnoreQueryFilters([QueryFilters.SoftDelete])
            .Select(x => new { x.Id, x.Code })
            .ToListAsync(cancellationToken)
            .ConfigureAwait(false);

        var existingTypeByCode = existingLeaveTypes.ToDictionary(x => x.Code, x => x.Id, StringComparer.OrdinalIgnoreCase);
        var typesToAdd = new List<LeaveType>();

        if (!existingTypeByCode.TryGetValue("ANNUAL", out Guid annualId))
        {
            var annual = LeaveType.Create(
                code: "ANNUAL",
                name: "Annual Leave",
                internationalName: "Annual Leave",
                isPaid: true,
                allowFullDay: true,
                allowHalfDay: true,
                allowHour: false,
                countWeeklyOffAsLeave: false,
                countPublicHolidayAsLeave: false,
                requiresAttachment: false,
                allowNegativeBalance: false,
                isCompOff: false);

            annualId = annual.Id;
            typesToAdd.Add(annual);
        }

        if (!existingTypeByCode.ContainsKey("SICK"))
        {
            typesToAdd.Add(LeaveType.Create(
                code: "SICK",
                name: "Sick Leave",
                internationalName: "Sick Leave",
                isPaid: true,
                allowFullDay: true,
                allowHalfDay: true,
                allowHour: false,
                countWeeklyOffAsLeave: false,
                countPublicHolidayAsLeave: false,
                requiresAttachment: false,
                allowNegativeBalance: false,
                isCompOff: false));
        }

        if (!existingTypeByCode.ContainsKey("COMP_OFF"))
        {
            typesToAdd.Add(LeaveType.Create(
                code: "COMP_OFF",
                name: "Compensatory Off",
                internationalName: "Compensatory Off",
                isPaid: true,
                allowFullDay: true,
                allowHalfDay: true,
                allowHour: false,
                countWeeklyOffAsLeave: false,
                countPublicHolidayAsLeave: false,
                requiresAttachment: false,
                allowNegativeBalance: false,
                isCompOff: true));
        }

        bool hasAnnualPolicy = await dbContext.LeavePolicies
            .IgnoreQueryFilters([QueryFilters.SoftDelete])
            .AnyAsync(x => x.Code == "ANNUAL-STD", cancellationToken)
            .ConfigureAwait(false);

        bool changed = false;

        if (typesToAdd.Count > 0)
        {
            await dbContext.LeaveTypes.AddRangeAsync(typesToAdd, cancellationToken).ConfigureAwait(false);
            changed = true;
        }

        if (!hasAnnualPolicy)
        {
            var annualPolicy = LeavePolicy.Create(
                leaveTypeId: annualId,
                code: "ANNUAL-STD",
                name: "Standard Annual Leave Policy",
                accrualType: AccrualType.UpfrontYearly,
                maxCarryOverDays: 5m,
                carryOverExpiryMonths: 3,
                blockOnUnscheduledDay: true);

            annualPolicy.ReplaceEntitlementRules(
            [
                (0, 11, 6m),
                (12, 35, 10m),
                (36, null, 15m)
            ]);

            await dbContext.LeavePolicies.AddAsync(annualPolicy, cancellationToken).ConfigureAwait(false);
            changed = true;
        }

        if (changed)
        {
            await dbContext.SaveChangesAsync(cancellationToken).ConfigureAwait(false);
            LogSeededDefaults();
        }
    }

    [LoggerMessage(Level = LogLevel.Information, Message = "Applied pending migrations for LeaveDbContext.")]
    private partial void LogMigrationsApplied();

    [LoggerMessage(Level = LogLevel.Information, Message = "Seeded default leave types and policy in LeaveDbContext.")]
    private partial void LogSeededDefaults();
}

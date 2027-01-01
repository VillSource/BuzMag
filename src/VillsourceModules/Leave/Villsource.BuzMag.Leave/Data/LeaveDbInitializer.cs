using FSH.Framework.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Villsource.BuzMag.Leave.Data.Seeding;
using Villsource.BuzMag.Leave.Domain.Identifiers;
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
        (LeaveTypeId annualId, bool typesChanged) = await EnsureDefaultLeaveTypesAsync(cancellationToken)
            .ConfigureAwait(false);
        bool policyChanged = await EnsureDefaultAnnualPolicyAsync(annualId, cancellationToken)
            .ConfigureAwait(false);

        if (typesChanged || policyChanged)
        {
            await dbContext.SaveChangesAsync(cancellationToken).ConfigureAwait(false);
            LogSeededDefaults();
        }
    }

    private async Task<(LeaveTypeId AnnualId, bool Changed)> EnsureDefaultLeaveTypesAsync(
        CancellationToken cancellationToken)
    {
        var existing = await dbContext.LeaveTypes
            .IgnoreQueryFilters([QueryFilters.SoftDelete])
            .Select(x => new { x.Id, x.Code })
            .ToListAsync(cancellationToken)
            .ConfigureAwait(false);

        var idByCode = existing.ToDictionary(x => x.Code, x => x.Id);
        var toAdd = new List<LeaveType>();

        foreach (var spec in LeaveDefaultSeedCatalog.DefaultLeaveTypes)
        {
            if (idByCode.ContainsKey(spec.Code))
            {
                continue;
            }

            LeaveType leaveType = LeaveType.Create(spec);
            idByCode[spec.Code] = leaveType.Id;
            toAdd.Add(leaveType);
        }

        if (toAdd.Count > 0)
        {
            await dbContext.LeaveTypes.AddRangeAsync(toAdd, cancellationToken).ConfigureAwait(false);
        }

        return (idByCode[LeaveDefaultSeedCatalog.AnnualCode], toAdd.Count > 0);
    }

    private async Task<bool> EnsureDefaultAnnualPolicyAsync(
        LeaveTypeId annualId,
        CancellationToken cancellationToken)
    {
        bool exists = await dbContext.LeavePolicies
            .IgnoreQueryFilters([QueryFilters.SoftDelete])
            .AnyAsync(x => x.Code == LeaveDefaultSeedCatalog.AnnualStandardPolicyCode, cancellationToken)
            .ConfigureAwait(false);

        if (exists)
        {
            return false;
        }

        LeavePolicy policy = LeavePolicy.Create(LeaveDefaultSeedCatalog.BuildAnnualStandardPolicySpec(annualId));
        policy.ReplaceEntitlementRules(LeaveDefaultSeedCatalog.AnnualStandardEntitlementRules);

        await dbContext.LeavePolicies.AddAsync(policy, cancellationToken).ConfigureAwait(false);
        return true;
    }

    [LoggerMessage(Level = LogLevel.Information, Message = "Applied pending migrations for LeaveDbContext.")]
    private partial void LogMigrationsApplied();

    [LoggerMessage(Level = LogLevel.Information, Message = "Seeded default leave types and policy in LeaveDbContext.")]
    private partial void LogSeededDefaults();
}

using Microsoft.EntityFrameworkCore;
using Villsource.FSH.Modules.Organization.Contracts.Services;
using Villsource.FSH.Modules.People.Contracts.Constants;
using Villsource.FSH.Modules.People.Data;

namespace Villsource.FSH.Modules.People.Services;

public sealed class PositionOccupancyProvider(PeopleDbContext dbContext) : IPositionOccupancyProvider
{
    public async Task<IReadOnlyDictionary<string, int>> GetActiveOccupancyCountsAsync(
        IReadOnlyCollection<string> positionRefIds,
        DateTimeOffset? asOfUtc = null,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(positionRefIds);

        var refs = positionRefIds
            .Where(r => !string.IsNullOrWhiteSpace(r))
            .Select(r => r.Trim())
            .Distinct(StringComparer.Ordinal)
            .ToArray();

        if (refs.Length == 0)
        {
            return new Dictionary<string, int>(StringComparer.Ordinal);
        }

        var utc = (asOfUtc ?? DateTimeOffset.UtcNow).ToUniversalTime();
        var probationKey = WorkRelationshipStatus.Probation.Key;
        var activeKey = WorkRelationshipStatus.Active.Key;

        // Evaluate headcount-consuming seat assignments effective at asOfUtc whose parent WorkRelationship
        // has an operational status slice (PROBATION or ACTIVE) effective at asOfUtc and whose Person is active.
        var counts = await dbContext.PositionAssignments
            .AsNoTracking()
            .Where(a =>
                refs.Contains(a.PositionRefId) &&
                a.ConsumesHeadcount &&
                (!a.EffectiveTo.HasValue || a.EffectiveTo.Value > a.EffectiveFrom) &&
                a.EffectiveFrom <= utc &&
                (!a.EffectiveTo.HasValue || a.EffectiveTo.Value > utc) &&
                dbContext.WorkRelationships.Any(wr =>
                    wr.Id == a.WorkRelationshipId &&
                    wr.Person != null &&
                    wr.Person.IsActive &&
                    wr.Periods.Any(p =>
                        (p.Status == probationKey || p.Status == activeKey) &&
                        (!p.EffectiveTo.HasValue || p.EffectiveTo.Value > p.EffectiveFrom) &&
                        p.EffectiveFrom <= utc &&
                        (!p.EffectiveTo.HasValue || p.EffectiveTo.Value > utc))))
            .GroupBy(a => a.PositionRefId)
            .Select(g => new { PositionRefId = g.Key, Count = g.Count() })
            .ToListAsync(cancellationToken)
            .ConfigureAwait(false);

        return counts.ToDictionary(x => x.PositionRefId, x => x.Count, StringComparer.Ordinal);
    }
}

using Microsoft.EntityFrameworkCore;
using Villsource.FSH.Modules.Employees.Contracts.Constants;
using Villsource.FSH.Modules.Employees.Data;
using Villsource.FSH.Modules.Organization.Contracts.Services;

namespace Villsource.FSH.Modules.Employees.Services;

public sealed class PositionOccupancyProvider(EmployeesDbContext dbContext) : IPositionOccupancyProvider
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
        var actingKey = EmploymentAssignmentType.Acting.Key;

        var counts = await dbContext.Employments
            .AsNoTracking()
            .Where(a =>
                refs.Contains(a.PositionRefId) &&
                a.IsActive &&
                a.AssignmentType != actingKey &&
                a.EffectiveFrom <= utc &&
                (a.EffectiveTo == null || a.EffectiveTo >= utc) &&
                a.Employee != null &&
                !a.Employee.IsDeleted &&
                a.Employee.IsActive)
            .GroupBy(a => a.PositionRefId)
            .Select(g => new { PositionRefId = g.Key, Count = g.Count() })
            .ToListAsync(cancellationToken)
            .ConfigureAwait(false);

        return counts.ToDictionary(x => x.PositionRefId, x => x.Count, StringComparer.Ordinal);
    }
}

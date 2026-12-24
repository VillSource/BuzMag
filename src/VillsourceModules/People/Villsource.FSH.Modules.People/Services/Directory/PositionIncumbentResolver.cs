using FSH.Framework.Persistence;
using Microsoft.EntityFrameworkCore;
using Villsource.FSH.Modules.People.Contracts.Constants;
using Villsource.FSH.Modules.People.Contracts.Services.Dtos;
using Villsource.FSH.Modules.People.Data;
using Villsource.FSH.Modules.People.Services.Directory.Specifications;

namespace Villsource.FSH.Modules.People.Services.Directory;

internal sealed class PositionIncumbentResolver(PeopleDbContext dbContext)
{
    public async Task<IReadOnlyList<PositionIncumbentWorkerDto>> GetPositionIncumbentsAsync(
        string positionRefId,
        bool includeActing,
        DateTimeOffset? asOfUtc,
        CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(positionRefId))
        {
            return [];
        }

        var trimmed = positionRefId.Trim();
        var map = await GetIncumbentsByPositionRefIdsAsync([trimmed], includeActing, asOfUtc, cancellationToken)
            .ConfigureAwait(false);

        return map.TryGetValue(trimmed, out var list) ? list : [];
    }

    public async Task<IReadOnlyDictionary<string, IReadOnlyList<PositionIncumbentWorkerDto>>> GetIncumbentsByPositionRefIdsAsync(
        IReadOnlyCollection<string> positionRefIds,
        bool includeActing,
        DateTimeOffset? asOfUtc,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(positionRefIds);

        var refs = positionRefIds
            .Where(r => !string.IsNullOrWhiteSpace(r))
            .Select(r => r.Trim())
            .Distinct(StringComparer.Ordinal)
            .ToArray();

        if (refs.Length == 0)
        {
            return new Dictionary<string, IReadOnlyList<PositionIncumbentWorkerDto>>(StringComparer.Ordinal);
        }

        var utc = (asOfUtc ?? DateTimeOffset.UtcNow).ToUniversalTime();

        var assignments = await dbContext.PositionAssignments
            .ApplySpecification(new GetActivePositionAssignmentsByPositionRefsSpec(refs, includeActing, utc))
            .ToListAsync(cancellationToken)
            .ConfigureAwait(false);

        if (assignments.Count == 0)
        {
            return refs.ToDictionary(r => r, _ => (IReadOnlyList<PositionIncumbentWorkerDto>)[], StringComparer.Ordinal);
        }

        var wrIds = assignments.Select(a => a.WorkRelationshipId).Distinct().ToArray();
        var relationships = await dbContext.WorkRelationships
            .ApplySpecification(new GetActiveWorkRelationshipsByIdsSpec(wrIds))
            .AsSplitQuery()
            .ToDictionaryAsync(w => w.Id, cancellationToken)
            .ConfigureAwait(false);

        var result = refs.ToDictionary(
            r => r,
            _ => new List<PositionIncumbentWorkerDto>(),
            StringComparer.Ordinal);

        foreach (var assignment in assignments)
        {
            if (!relationships.TryGetValue(assignment.WorkRelationshipId, out var wr) || wr.Person is null)
            {
                continue;
            }

            var statusAsOf = wr.GetStatusAsOf(utc);
            if (!WorkRelationshipStatus.FromKey(statusAsOf).IsOperational)
            {
                continue;
            }

            var workerDto = wr.ToWorkerDirectoryDto(wr.Person, utc);
            result[assignment.PositionRefId].Add(assignment.ToIncumbentWorkerDto(workerDto));
        }

        return result.ToDictionary(
            kvp => kvp.Key,
            kvp => (IReadOnlyList<PositionIncumbentWorkerDto>)kvp.Value,
            StringComparer.Ordinal);
    }
}

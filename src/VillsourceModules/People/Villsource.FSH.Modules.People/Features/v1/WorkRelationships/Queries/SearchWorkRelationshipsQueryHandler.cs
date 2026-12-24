using FSH.Framework.Persistence;
using FSH.Framework.Shared.Persistence;
using Mediator;
using Microsoft.EntityFrameworkCore;
using Villsource.FSH.Modules.People.Contracts.Constants;
using Villsource.FSH.Modules.People.Contracts.v1.WorkRelationships;
using Villsource.FSH.Modules.People.Data;
using Villsource.FSH.Modules.People.Features.v1.WorkRelationships.Specifications;

namespace Villsource.FSH.Modules.People.Features.v1.WorkRelationships.Queries;

public sealed class SearchWorkRelationshipsQueryHandler(PeopleDbContext dbContext)
    : IRequestHandler<SearchWorkRelationshipsQuery, PagedResponse<WorkRelationshipSummaryDto>>
{
    public async ValueTask<PagedResponse<WorkRelationshipSummaryDto>> Handle(
        SearchWorkRelationshipsQuery request,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(request);

        var evaluatedUtc = (request.AsOfUtc ?? DateTimeOffset.UtcNow).ToUniversalTime();
        bool useILike = dbContext.Database.IsNpgsql();

        var pagedRows = await dbContext.WorkRelationships
            .ApplySpecification(new SearchWorkRelationshipsSpec(request, evaluatedUtc, useILike))
            .ToPagedResponseAsync(request, cancellationToken)
            .ConfigureAwait(false);

        if (pagedRows.Items.Count == 0)
        {
            return new PagedResponse<WorkRelationshipSummaryDto>
            {
                Items = Array.Empty<WorkRelationshipSummaryDto>(),
                PageNumber = pagedRows.PageNumber,
                PageSize = pagedRows.PageSize,
                TotalCount = pagedRows.TotalCount,
                TotalPages = pagedRows.TotalPages
            };
        }

        var wrIds = pagedRows.Items.Select(r => r.Id).Distinct().ToArray();

        // Batch-fetch active primary seats in a single indexed query (replaces 4 correlated LATERAL subqueries per row)
        var seatRows = await dbContext.PositionAssignments
            .AsNoTracking()
            .Where(a =>
                wrIds.Contains(a.WorkRelationshipId) &&
                a.IsPrimary &&
                (!a.EffectiveTo.HasValue || a.EffectiveTo.Value > a.EffectiveFrom) &&
                a.EffectiveFrom <= evaluatedUtc &&
                (!a.EffectiveTo.HasValue || a.EffectiveTo.Value > evaluatedUtc))
            .Select(a => new
            {
                a.WorkRelationshipId,
                a.EffectiveFrom,
                a.PositionRefId,
                a.PositionCode,
                a.PositionTitle,
                a.OrgUnitRefId
            })
            .ToListAsync(cancellationToken)
            .ConfigureAwait(false);

        var primarySeatsByWr = seatRows
            .GroupBy(a => a.WorkRelationshipId)
            .ToDictionary(
                g => g.Key,
                g => g.OrderByDescending(x => x.EffectiveFrom).First());

        // Only query status periods when evaluating a specific point-in-time AsOfUtc
        Dictionary<Guid, string>? statusAsOfByWr = null;
        if (request.AsOfUtc.HasValue)
        {
            var periodRows = await dbContext.WorkRelationshipPeriods
                .AsNoTracking()
                .Where(p =>
                    wrIds.Contains(p.WorkRelationshipId) &&
                    (!p.EffectiveTo.HasValue || p.EffectiveTo.Value > p.EffectiveFrom) &&
                    p.EffectiveFrom <= evaluatedUtc &&
                    (!p.EffectiveTo.HasValue || p.EffectiveTo.Value > evaluatedUtc))
                .Select(p => new { p.WorkRelationshipId, p.EffectiveFrom, p.Status })
                .ToListAsync(cancellationToken)
                .ConfigureAwait(false);

            statusAsOfByWr = periodRows
                .GroupBy(p => p.WorkRelationshipId)
                .ToDictionary(
                    g => g.Key,
                    g => g.OrderByDescending(x => x.EffectiveFrom).First().Status);
        }

        var items = pagedRows.Items
            .Select(row =>
            {
                var dto = row.Dto;

                if (statusAsOfByWr is not null)
                {
                    if (dto.CurrentStatus == WorkRelationshipStatus.CancelledHire.Key)
                    {
                        dto = dto with { StatusAsOf = WorkRelationshipStatus.CancelledHire.Key };
                    }
                    else if (evaluatedUtc < row.OriginalHireDate)
                    {
                        dto = dto with { StatusAsOf = WorkRelationshipStatus.PendingHire.Key };
                    }
                    else if (statusAsOfByWr.TryGetValue(row.Id, out var statusAsOf))
                    {
                        dto = dto with { StatusAsOf = statusAsOf };
                    }
                }

                if (primarySeatsByWr.TryGetValue(row.Id, out var seat))
                {
                    dto = dto with
                    {
                        PrimaryPositionRefId = seat.PositionRefId,
                        PrimaryPositionCode = seat.PositionCode,
                        PrimaryPositionTitle = seat.PositionTitle,
                        PrimaryOrgUnitRefId = seat.OrgUnitRefId
                    };
                }

                return dto;
            })
            .ToList();

        return new PagedResponse<WorkRelationshipSummaryDto>
        {
            Items = items,
            PageNumber = pagedRows.PageNumber,
            PageSize = pagedRows.PageSize,
            TotalCount = pagedRows.TotalCount,
            TotalPages = pagedRows.TotalPages
        };
    }
}

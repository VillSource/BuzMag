using FluentValidation;
using FSH.Framework.Shared.Persistence;
using Mediator;
using Microsoft.EntityFrameworkCore;
using Villsource.BuzMag.Leave.Contracts.v1.LeavePolicies;
using Villsource.BuzMag.Leave.Data;
using Villsource.BuzMag.Leave.Domain.Identifiers;
using Villsource.BuzMag.Leave.Domain.LeavePolicies;
using Villsource.BuzMag.Leave.Features.v1.Shared;

namespace Villsource.BuzMag.Leave.Features.v1.LeavePolicies;

public sealed class SearchLeavePoliciesQueryValidator : AbstractValidator<SearchLeavePoliciesQuery>
{
    public SearchLeavePoliciesQueryValidator()
    {
        RuleFor(x => x.PageNumber).GreaterThanOrEqualTo(1);
        RuleFor(x => x.PageSize).InclusiveBetween(1, 200);
    }
}

public sealed class SearchLeavePoliciesQueryHandler(LeaveDbContext dbContext)
    : IQueryHandler<SearchLeavePoliciesQuery, PagedResponse<LeavePolicyDto>>
{
    public async ValueTask<PagedResponse<LeavePolicyDto>> Handle(
        SearchLeavePoliciesQuery query,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(query);

        IQueryable<LeavePolicy>? filtered = await BuildFilteredQueryAsync(query, cancellationToken).ConfigureAwait(false);
        if (filtered is null)
        {
            return LeaveSearchFilterExtensions.EmptyPage<LeavePolicyDto>(query.PageNumber, query.PageSize);
        }

        PagedResponse<LeavePolicy> page = await PagedResponseHelper
            .CreateAsync(filtered.OrderBy(x => x.Code), query.PageNumber, query.PageSize, cancellationToken)
            .ConfigureAwait(false);

        List<LeaveTypeId> typeIds = page.Items.Select(x => x.LeaveTypeId).Distinct().ToList();
        Dictionary<LeaveTypeId, string> typeRefMap = await LeaveReferenceLookup
            .LoadLeaveTypeRefMapAsync(dbContext, typeIds, cancellationToken)
            .ConfigureAwait(false);

        return new PagedResponse<LeavePolicyDto>
        {
            Items = page.Items
                .Select(entity => LeavePolicyMapper.ToDto(
                    entity,
                    typeRefMap.GetValueOrDefault(entity.LeaveTypeId, string.Empty)))
                .ToList(),
            PageNumber = page.PageNumber,
            PageSize = page.PageSize,
            TotalCount = page.TotalCount,
            TotalPages = page.TotalPages
        };
    }

    private async Task<IQueryable<LeavePolicy>?> BuildFilteredQueryAsync(
        SearchLeavePoliciesQuery query,
        CancellationToken cancellationToken)
    {
        IQueryable<LeavePolicy> q = dbContext.LeavePolicies
            .AsNoTracking()
            .Include(x => x.EntitlementRules);

        if (!string.IsNullOrWhiteSpace(query.LeaveTypeRefId))
        {
            LeaveTypeId? leaveTypeId = await LeaveReferenceLookup
                .FindLeaveTypeIdAsync(dbContext, query.LeaveTypeRefId, cancellationToken)
                .ConfigureAwait(false);

            if (!leaveTypeId.HasValue)
            {
                return null;
            }

            q = q.Where(x => x.LeaveTypeId == leaveTypeId.Value);
        }

        if (query.IsActive.HasValue)
        {
            q = q.Where(x => x.IsActive == query.IsActive.Value);
        }

        return q.ApplyKeywordFilter(dbContext, query.Keyword);
    }
}

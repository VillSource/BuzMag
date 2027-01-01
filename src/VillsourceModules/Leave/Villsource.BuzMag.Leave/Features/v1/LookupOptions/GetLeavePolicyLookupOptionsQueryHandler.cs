using FluentValidation;
using FSH.Framework.Shared.Persistence;
using Mediator;
using Microsoft.EntityFrameworkCore;
using Villsource.BuzMag.Leave.Contracts.v1.LookupOptions;
using Villsource.BuzMag.Leave.Data;
using Villsource.BuzMag.Leave.Domain.Identifiers;
using Villsource.BuzMag.Leave.Domain.LeavePolicies;
using Villsource.BuzMag.Leave.Features.v1.Shared;
using Villsource.ObjectValue;

namespace Villsource.BuzMag.Leave.Features.v1.LookupOptions;

public sealed class GetLeavePolicyLookupOptionsQueryValidator : AbstractValidator<GetLeavePolicyLookupOptionsQuery>
{
    public GetLeavePolicyLookupOptionsQueryValidator()
    {
        RuleFor(x => x.PageNumber).GreaterThanOrEqualTo(1);
        RuleFor(x => x.PageSize).InclusiveBetween(1, 200);
    }
}

public sealed class GetLeavePolicyLookupOptionsQueryHandler(LeaveDbContext dbContext)
    : IRequestHandler<GetLeavePolicyLookupOptionsQuery, PagedResponse<UnifiedOptionItemDto>>
{
    public async ValueTask<PagedResponse<UnifiedOptionItemDto>> Handle(
        GetLeavePolicyLookupOptionsQuery request,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(request);
        (int page, int size) = LeaveSearchFilterExtensions.NormalizePaging(request.PageNumber, request.PageSize);

        IQueryable<LeavePolicy>? src = await BuildFilteredQueryAsync(request, cancellationToken).ConfigureAwait(false);
        if (src is null)
        {
            return LeaveSearchFilterExtensions.EmptyPage<UnifiedOptionItemDto>(page, size);
        }

        IQueryable<LeavePolicyLookupRow> projected = src
            .OrderBy(x => x.Code)
            .Select(x => new LeavePolicyLookupRow(x.ReferenceId, x.Code, x.Name, x.LeaveTypeId, x.AccrualType, x.IsActive));

        PagedResponse<LeavePolicyLookupRow> paged = await PagedResponseHelper
            .CreateAsync(projected, page, size, cancellationToken)
            .ConfigureAwait(false);

        List<LeaveTypeId> typeIds = paged.Items.Select(x => x.LeaveTypeId).Distinct().ToList();
        Dictionary<LeaveTypeId, string> typeRefMap = await LeaveReferenceLookup
            .LoadLeaveTypeRefMapAsync(dbContext, typeIds, cancellationToken)
            .ConfigureAwait(false);

        return new PagedResponse<UnifiedOptionItemDto>
        {
            Items = paged.Items
                .Select(row => LeaveLookupOptionMapper.ToOptionItem(row, typeRefMap.GetValueOrDefault(row.LeaveTypeId, string.Empty)))
                .ToList(),
            PageNumber = paged.PageNumber,
            PageSize = paged.PageSize,
            TotalCount = paged.TotalCount,
            TotalPages = paged.TotalPages
        };
    }

    private async Task<IQueryable<LeavePolicy>?> BuildFilteredQueryAsync(
        GetLeavePolicyLookupOptionsQuery request,
        CancellationToken cancellationToken)
    {
        IQueryable<LeavePolicy> src = dbContext.LeavePolicies.AsNoTracking();

        if (!string.IsNullOrWhiteSpace(request.LeaveTypeRefId))
        {
            LeaveTypeId? leaveTypeId = await LeaveReferenceLookup
                .FindLeaveTypeIdAsync(dbContext, request.LeaveTypeRefId, cancellationToken)
                .ConfigureAwait(false);

            if (!leaveTypeId.HasValue)
            {
                return null;
            }

            src = src.Where(x => x.LeaveTypeId == leaveTypeId.Value);
        }

        if (request.IsActive.HasValue)
        {
            src = src.Where(x => x.IsActive == request.IsActive.Value);
        }

        return src.ApplyKeywordFilter(dbContext, request.Keyword);
    }
}

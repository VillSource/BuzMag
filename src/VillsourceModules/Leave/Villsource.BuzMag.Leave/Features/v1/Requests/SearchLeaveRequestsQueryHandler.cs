using FluentValidation;
using FSH.Framework.Shared.Persistence;
using Mediator;
using Microsoft.EntityFrameworkCore;
using Villsource.BuzMag.Leave.Contracts.Constants;
using Villsource.BuzMag.Leave.Contracts.v1.Requests;
using Villsource.BuzMag.Leave.Data;
using Villsource.BuzMag.Leave.Domain.Identifiers;
using Villsource.BuzMag.Leave.Domain.Requests;
using Villsource.BuzMag.Leave.Domain.ValueObjects;
using Villsource.BuzMag.Leave.Features.v1.Shared;

namespace Villsource.BuzMag.Leave.Features.v1.Requests;

public sealed class SearchLeaveRequestsQueryValidator : AbstractValidator<SearchLeaveRequestsQuery>
{
    public SearchLeaveRequestsQueryValidator()
    {
        RuleFor(x => x.PageNumber).GreaterThanOrEqualTo(1);
        RuleFor(x => x.PageSize).InclusiveBetween(1, 200);
        RuleFor(x => x.Status)
            .Must(LeaveRequestStatus.IsValidKey)
            .When(x => !string.IsNullOrWhiteSpace(x.Status))
            .WithMessage($"Status must be one of: {LeaveRequestStatus.AllowedKeysDescription}.");
    }
}

public sealed class SearchLeaveRequestsQueryHandler(LeaveDbContext dbContext)
    : IQueryHandler<SearchLeaveRequestsQuery, PagedResponse<LeaveRequestDto>>
{
    public async ValueTask<PagedResponse<LeaveRequestDto>> Handle(
        SearchLeaveRequestsQuery query,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(query);
        (int pageNumber, int pageSize) = LeaveSearchFilterExtensions.NormalizePaging(query.PageNumber, query.PageSize);

        IQueryable<LeaveRequest>? q = await BuildFilteredQueryAsync(query, cancellationToken).ConfigureAwait(false);
        if (q is null)
        {
            return LeaveSearchFilterExtensions.EmptyPage<LeaveRequestDto>(pageNumber, pageSize);
        }

        PagedResponse<LeaveRequest> page = await PagedResponseHelper.CreateAsync(
            q.OrderByDescending(x => x.StartDate).ThenByDescending(x => x.RequestNo),
            pageNumber,
            pageSize,
            cancellationToken).ConfigureAwait(false);

        List<LeaveTypeId> typeIds = page.Items.Select(x => x.LeaveTypeId).Distinct().ToList();
        Dictionary<LeaveTypeId, string> typeRefMap = await LeaveReferenceLookup
            .LoadLeaveTypeRefMapAsync(dbContext, typeIds, cancellationToken)
            .ConfigureAwait(false);

        return new PagedResponse<LeaveRequestDto>
        {
            Items = page.Items
                .Select(entity => LeaveRequestMapper.ToDto(entity, typeRefMap.GetValueOrDefault(entity.LeaveTypeId, string.Empty)))
                .ToList(),
            PageNumber = page.PageNumber,
            PageSize = page.PageSize,
            TotalCount = page.TotalCount,
            TotalPages = page.TotalPages
        };
    }

    private async Task<IQueryable<LeaveRequest>?> BuildFilteredQueryAsync(
        SearchLeaveRequestsQuery query,
        CancellationToken cancellationToken)
    {
        IQueryable<LeaveRequest> q = dbContext.LeaveRequests
            .AsNoTracking()
            .Include(x => x.Days);

        if (!string.IsNullOrWhiteSpace(query.EmployeeRefId))
        {
            if (!EmployeeRefId.TryFrom(query.EmployeeRefId, out EmployeeRefId employeeRefId))
            {
                return null;
            }

            q = q.Where(x => x.EmployeeRefId == employeeRefId);
        }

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

        if (query.PolicyYear.HasValue)
        {
            if (!PolicyYear.TryFrom(query.PolicyYear.Value, out PolicyYear policyYear))
            {
                return null;
            }

            q = q.Where(x => x.PolicyYear == policyYear);
        }

        return ApplyStatusAndDateFilters(q, query);
    }

    private static IQueryable<LeaveRequest> ApplyStatusAndDateFilters(
        IQueryable<LeaveRequest> q,
        SearchLeaveRequestsQuery query)
    {
        if (!string.IsNullOrWhiteSpace(query.Status))
        {
            LeaveRequestStatus status = LeaveRequestStatus.FromKey(query.Status);
            q = q.Where(x => x.Status == status);
        }

        if (query.FromDate.HasValue)
        {
            q = q.Where(x => x.EndDate >= query.FromDate.Value);
        }

        if (query.ToDate.HasValue)
        {
            q = q.Where(x => x.StartDate <= query.ToDate.Value);
        }

        return q;
    }
}

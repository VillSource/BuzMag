using FluentValidation;
using FSH.Framework.Shared.Persistence;
using Mediator;
using Microsoft.EntityFrameworkCore;
using Villsource.BuzMag.Leave.Contracts.v1.WorkflowBindings;
using Villsource.BuzMag.Leave.Data;
using Villsource.BuzMag.Leave.Domain.Identifiers;
using Villsource.BuzMag.Leave.Domain.ValueObjects;
using Villsource.BuzMag.Leave.Domain.Workflows;
using Villsource.BuzMag.Leave.Features.v1.Shared;

namespace Villsource.BuzMag.Leave.Features.v1.WorkflowBindings;

public sealed class SearchLeaveWorkflowBindingsQueryValidator : AbstractValidator<SearchLeaveWorkflowBindingsQuery>
{
    public SearchLeaveWorkflowBindingsQueryValidator()
    {
        RuleFor(x => x.PageNumber).GreaterThanOrEqualTo(1);
        RuleFor(x => x.PageSize).InclusiveBetween(1, 200);
    }
}

public sealed class SearchLeaveWorkflowBindingsQueryHandler(LeaveDbContext dbContext)
    : IQueryHandler<SearchLeaveWorkflowBindingsQuery, PagedResponse<LeaveWorkflowBindingDto>>
{
    public async ValueTask<PagedResponse<LeaveWorkflowBindingDto>> Handle(
        SearchLeaveWorkflowBindingsQuery query,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(query);

        IQueryable<LeaveWorkflowBinding>? filteredQuery = await ApplyFiltersAsync(query, cancellationToken)
            .ConfigureAwait(false);

        if (filteredQuery is null)
        {
            return LeaveSearchFilterExtensions.EmptyPage<LeaveWorkflowBindingDto>(query.PageNumber, query.PageSize);
        }

        PagedResponse<LeaveWorkflowBinding> page = await PagedResponseHelper.CreateAsync(
            filteredQuery.OrderByDescending(x => x.Priority).ThenBy(x => x.TriggerKey),
            query.PageNumber,
            query.PageSize,
            cancellationToken).ConfigureAwait(false);

        List<LeaveTypeId> typeIds = page.Items
            .Where(x => x.LeaveTypeId.HasValue)
            .Select(x => x.LeaveTypeId!.Value)
            .Distinct()
            .ToList();

        Dictionary<LeaveTypeId, string> typeRefMap = await LeaveReferenceLookup
            .LoadLeaveTypeRefMapAsync(dbContext, typeIds, cancellationToken)
            .ConfigureAwait(false);

        return new PagedResponse<LeaveWorkflowBindingDto>
        {
            Items = page.Items
                .Select(x => WorkflowBindingMapper.ToDto(
                    x,
                    x.LeaveTypeId.HasValue ? typeRefMap.GetValueOrDefault(x.LeaveTypeId.Value) : null))
                .ToList(),
            PageNumber = page.PageNumber,
            PageSize = page.PageSize,
            TotalCount = page.TotalCount,
            TotalPages = page.TotalPages
        };
    }

    private async Task<IQueryable<LeaveWorkflowBinding>?> ApplyFiltersAsync(
        SearchLeaveWorkflowBindingsQuery query,
        CancellationToken cancellationToken)
    {
        IQueryable<LeaveWorkflowBinding> filtered = dbContext.LeaveWorkflowBindings.AsNoTracking();

        if (!string.IsNullOrWhiteSpace(query.TriggerKey))
        {
            if (!WorkflowTriggerKey.TryFrom(query.TriggerKey, out WorkflowTriggerKey triggerKey))
            {
                return null;
            }

            filtered = filtered.Where(x => x.TriggerKey == triggerKey);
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

            filtered = filtered.Where(x => x.LeaveTypeId == leaveTypeId.Value);
        }

        if (!string.IsNullOrWhiteSpace(query.BranchRefId))
        {
            if (!BranchRefId.TryFrom(query.BranchRefId, out BranchRefId branchRefId))
            {
                return null;
            }

            filtered = filtered.Where(x => x.BranchRefId == branchRefId);
        }

        if (query.IsActive.HasValue)
        {
            filtered = filtered.Where(x => x.IsActive == query.IsActive.Value);
        }

        return filtered;
    }
}

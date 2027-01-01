using FluentValidation;
using FSH.Framework.Core.Exceptions;
using FSH.Framework.Shared.Persistence;
using Mediator;
using Microsoft.EntityFrameworkCore;
using Villsource.BuzMag.Leave.Contracts.v1.LeaveBalances;
using Villsource.BuzMag.Leave.Data;
using Villsource.BuzMag.Leave.Domain.Identifiers;
using Villsource.BuzMag.Leave.Domain.LeaveBalances;
using Villsource.BuzMag.Leave.Features.v1.Shared;

namespace Villsource.BuzMag.Leave.Features.v1.LeaveBalances;

public sealed class GetLeaveLedgerEntriesQueryValidator : AbstractValidator<GetLeaveLedgerEntriesQuery>
{
    public GetLeaveLedgerEntriesQueryValidator()
    {
        RuleFor(x => x.RefId).NotEmpty();
        RuleFor(x => x.PageNumber).GreaterThanOrEqualTo(1);
        RuleFor(x => x.PageSize).InclusiveBetween(1, 200);
    }
}

public sealed class GetLeaveLedgerEntriesQueryHandler(LeaveDbContext dbContext)
    : IQueryHandler<GetLeaveLedgerEntriesQuery, PagedResponse<LeaveLedgerEntryDto>>
{
    public async ValueTask<PagedResponse<LeaveLedgerEntryDto>> Handle(
        GetLeaveLedgerEntriesQuery query,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(query);

        string trimmedRefId = query.RefId?.Trim() ?? string.Empty;
        if (!LeaveBalanceRefId.TryFrom(trimmedRefId, out LeaveBalanceRefId leaveBalanceRefId))
        {
            throw new NotFoundException($"Leave balance '{trimmedRefId}' was not found.");
        }

        LeaveBalanceId? leaveBalanceId = await dbContext.LeaveBalances
            .AsNoTracking()
            .Where(x => x.ReferenceId == leaveBalanceRefId)
            .Select(x => (LeaveBalanceId?)x.Id)
            .FirstOrDefaultAsync(cancellationToken)
            .ConfigureAwait(false);

        if (!leaveBalanceId.HasValue)
        {
            throw new NotFoundException($"Leave balance '{leaveBalanceRefId.Value}' was not found.");
        }

        PagedResponse<LeaveLedgerEntry> page = await PagedResponseHelper.CreateAsync(
            dbContext.LeaveLedgerEntries
                .AsNoTracking()
                .Where(x => x.LeaveBalanceId == leaveBalanceId.Value)
                .OrderByDescending(x => x.CreatedAt),
            query.PageNumber,
            query.PageSize,
            cancellationToken).ConfigureAwait(false);

        List<LeaveRequestId> refEntityIds = page.Items
            .Where(x => x.ReferenceEntityId.HasValue)
            .Select(x => x.ReferenceEntityId!.Value)
            .Distinct()
            .ToList();

        Dictionary<LeaveRequestId, string> requestRefMap = await LeaveReferenceLookup
            .LoadLeaveRequestRefMapAsync(dbContext, refEntityIds, cancellationToken)
            .ConfigureAwait(false);

        return new PagedResponse<LeaveLedgerEntryDto>
        {
            Items = page.Items
                .Select(entry => LeaveBalanceMapper.ToLedgerEntryDto(entry, leaveBalanceRefId.Value, requestRefMap))
                .ToList(),
            PageNumber = page.PageNumber,
            PageSize = page.PageSize,
            TotalCount = page.TotalCount,
            TotalPages = page.TotalPages
        };
    }
}

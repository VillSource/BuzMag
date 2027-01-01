using FluentValidation;
using FSH.Framework.Core.Exceptions;
using Mediator;
using Microsoft.EntityFrameworkCore;
using Villsource.BuzMag.Leave.Contracts.Constants;
using Villsource.BuzMag.Leave.Contracts.v1.Requests;
using Villsource.BuzMag.Leave.Data;
using Villsource.BuzMag.Leave.Domain.Identifiers;
using Villsource.BuzMag.Leave.Features.v1.Shared;
using Villsource.BuzMag.Leave.Services;

namespace Villsource.BuzMag.Leave.Features.v1.Requests;

public sealed class PreviewLeaveRequestQueryValidator : AbstractValidator<PreviewLeaveRequestQuery>
{
    public PreviewLeaveRequestQueryValidator()
    {
        RuleFor(x => x.EmployeeRefId).NotEmpty();
        RuleFor(x => x.LeaveTypeRefId).NotEmpty();
        RuleFor(x => x.EndDate).GreaterThanOrEqualTo(x => x.StartDate);
        RuleFor(x => x.Portion)
            .Must(LeaveDayPortion.IsValidKey)
            .WithMessage($"Portion must be one of: {LeaveDayPortion.AllowedKeysDescription}.");
        RuleFor(x => x.RequestedHoursPerDay)
            .GreaterThan(0m)
            .When(x => string.Equals(x.Portion, LeaveDayPortion.Hours.Key, StringComparison.OrdinalIgnoreCase));
    }
}

public sealed class PreviewLeaveRequestQueryHandler(
    LeaveDbContext dbContext,
    ILeaveCalculationService calculationService)
    : IQueryHandler<PreviewLeaveRequestQuery, LeaveCalculationResultDto>
{
    public async ValueTask<LeaveCalculationResultDto> Handle(
        PreviewLeaveRequestQuery query,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(query);

        LeaveTypeId? leaveTypeId = await LeaveReferenceLookup
            .FindLeaveTypeIdAsync(dbContext, query.LeaveTypeRefId, cancellationToken)
            .ConfigureAwait(false);

        if (!leaveTypeId.HasValue)
        {
            throw new NotFoundException($"Leave type '{query.LeaveTypeRefId.Trim()}' was not found.");
        }

        LeaveRequestId? excludeLeaveRequestId = null;
        if (!string.IsNullOrWhiteSpace(query.ExcludeLeaveRequestRefId)
            && LeaveRequestRefId.TryFrom(query.ExcludeLeaveRequestRefId, out LeaveRequestRefId excludeRefId))
        {
            excludeLeaveRequestId = await dbContext.LeaveRequests
                .AsNoTracking()
                .Where(x => x.ReferenceId == excludeRefId)
                .Select(x => (LeaveRequestId?)x.Id)
                .FirstOrDefaultAsync(cancellationToken)
                .ConfigureAwait(false);
        }

        LeaveDayPortion portion = LeaveDayPortion.FromKey(query.Portion);
        return await calculationService.CalculateAsync(
            query.EmployeeRefId.Trim(),
            leaveTypeId.Value.Value,
            query.StartDate,
            query.EndDate,
            portion,
            query.RequestedHoursPerDay,
            excludeLeaveRequestId?.Value,
            cancellationToken).ConfigureAwait(false);
    }
}

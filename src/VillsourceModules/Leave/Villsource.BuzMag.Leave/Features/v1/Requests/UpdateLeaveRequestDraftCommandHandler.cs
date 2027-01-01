using FluentValidation;
using FSH.Framework.Core.Exceptions;
using Mediator;
using Microsoft.EntityFrameworkCore;
using Villsource.BuzMag.Leave.Contracts.Constants;
using Villsource.BuzMag.Leave.Contracts.v1.Requests;
using Villsource.BuzMag.Leave.Data;
using Villsource.BuzMag.Leave.Domain;
using Villsource.BuzMag.Leave.Domain.Identifiers;
using Villsource.BuzMag.Leave.Domain.LeaveTypes;
using Villsource.BuzMag.Leave.Domain.Requests;
using Villsource.BuzMag.Leave.Domain.ValueObjects;
using Villsource.BuzMag.Leave.Features.v1.Shared;

namespace Villsource.BuzMag.Leave.Features.v1.Requests;

public sealed class UpdateLeaveRequestDraftCommandValidator : AbstractValidator<UpdateLeaveRequestDraftCommand>
{
    public UpdateLeaveRequestDraftCommandValidator()
    {
        RuleFor(x => x.RefId).NotEmpty();
        RuleFor(x => x.LeaveTypeRefId).NotEmpty();
        RuleFor(x => x.EndDate).GreaterThanOrEqualTo(x => x.StartDate);
        RuleFor(x => x.Portion)
            .Must(LeaveDayPortion.IsValidKey)
            .WithMessage($"Portion must be one of: {LeaveDayPortion.AllowedKeysDescription}.");
        RuleFor(x => x.RequestedHoursPerDay)
            .GreaterThan(0m)
            .When(x => string.Equals(x.Portion, LeaveDayPortion.Hours.Key, StringComparison.OrdinalIgnoreCase));
        RuleFor(x => x.Reason).MaximumLength(LeaveRules.MaxReasonLength);
    }
}

public sealed class UpdateLeaveRequestDraftCommandHandler(LeaveDbContext dbContext)
    : ICommandHandler<UpdateLeaveRequestDraftCommand, Unit>
{
    public async ValueTask<Unit> Handle(UpdateLeaveRequestDraftCommand command, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(command);

        if (!LeaveRequestRefId.TryFrom(command.RefId, out LeaveRequestRefId requestRefId))
        {
            throw new NotFoundException($"Leave request '{command.RefId.Trim()}' was not found.");
        }

        LeaveRequest entity = await dbContext.LeaveRequests
            .Include(x => x.Days)
            .FirstOrDefaultAsync(x => x.ReferenceId == requestRefId, cancellationToken)
            .ConfigureAwait(false)
            ?? throw new NotFoundException($"Leave request '{requestRefId.Value}' was not found.");

        entity.EnsureEditable();

        LeaveType leaveType = await LeaveReferenceLookup
            .RequireActiveLeaveTypeAsync(dbContext, command.LeaveTypeRefId, cancellationToken)
            .ConfigureAwait(false);

        LeaveDateRange dateRange = LeaveDateRange.Create(command.StartDate, command.EndDate);
        LeaveDurationSpec duration = LeaveDurationSpec.Create(
            LeaveDayPortion.FromKey(command.Portion),
            command.RequestedHoursPerDay);

        if (entity.Days.Count > 0)
        {
            dbContext.LeaveRequestDays.RemoveRange(entity.Days.ToList());
            entity.ClearCalculatedSnapshot();
        }

        entity.UpdateDraft(leaveType.Id, dateRange, duration, command.Reason, command.AttachmentRefs);

        await dbContext.SaveChangesAsync(cancellationToken).ConfigureAwait(false);
        return Unit.Value;
    }
}

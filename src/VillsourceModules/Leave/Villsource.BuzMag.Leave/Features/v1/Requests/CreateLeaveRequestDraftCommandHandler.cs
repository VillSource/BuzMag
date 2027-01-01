using FluentValidation;
using Mediator;
using Villsource.BuzMag.Leave.Contracts.Constants;
using Villsource.BuzMag.Leave.Contracts.v1.Requests;
using Villsource.BuzMag.Leave.Data;
using Villsource.BuzMag.Leave.Domain;
using Villsource.BuzMag.Leave.Domain.Identifiers;
using Villsource.BuzMag.Leave.Domain.LeaveTypes;
using Villsource.BuzMag.Leave.Domain.Requests;
using Villsource.BuzMag.Leave.Domain.Specs;
using Villsource.BuzMag.Leave.Domain.ValueObjects;
using Villsource.BuzMag.Leave.Features.v1.Shared;

namespace Villsource.BuzMag.Leave.Features.v1.Requests;

public sealed class CreateLeaveRequestDraftCommandValidator : AbstractValidator<CreateLeaveRequestDraftCommand>
{
    public CreateLeaveRequestDraftCommandValidator()
    {
        RuleFor(x => x.EmployeeRefId).NotEmpty().MaximumLength(LeaveRules.MaxRefIdLength);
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

public sealed class CreateLeaveRequestDraftCommandHandler(LeaveDbContext dbContext)
    : ICommandHandler<CreateLeaveRequestDraftCommand, string>
{
    public async ValueTask<string> Handle(CreateLeaveRequestDraftCommand command, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(command);

        LeaveType leaveType = await LeaveReferenceLookup
            .RequireActiveLeaveTypeAsync(dbContext, command.LeaveTypeRefId, cancellationToken)
            .ConfigureAwait(false);

        LeaveDateRange dateRange = LeaveDateRange.Create(command.StartDate, command.EndDate);
        LeaveDurationSpec duration = LeaveDurationSpec.Create(
            LeaveDayPortion.FromKey(command.Portion),
            command.RequestedHoursPerDay);

        var spec = new LeaveRequestDraftSpec(
            LeaveRequestNo.Generate(command.StartDate),
            EmployeeRefId.From(command.EmployeeRefId),
            leaveType.Id,
            dateRange,
            duration,
            command.Reason,
            command.AttachmentRefs);

        LeaveRequest entity = LeaveRequest.CreateDraft(spec);

        await dbContext.LeaveRequests.AddAsync(entity, cancellationToken).ConfigureAwait(false);
        await dbContext.SaveChangesAsync(cancellationToken).ConfigureAwait(false);
        return entity.ReferenceId.Value;
    }
}

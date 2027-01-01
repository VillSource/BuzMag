using FluentValidation;
using FSH.Framework.Core.Exceptions;
using Mediator;
using Microsoft.EntityFrameworkCore;
using Villsource.BuzMag.Leave.Contracts.v1.LeaveTypes;
using Villsource.BuzMag.Leave.Data;
using Villsource.BuzMag.Leave.Domain;
using Villsource.BuzMag.Leave.Domain.Identifiers;
using Villsource.BuzMag.Leave.Domain.LeaveTypes;
using Villsource.BuzMag.Leave.Domain.Specs;
using Villsource.BuzMag.Leave.Domain.ValueObjects;

namespace Villsource.BuzMag.Leave.Features.v1.LeaveTypes;

public sealed class UpdateLeaveTypeCommandValidator : AbstractValidator<UpdateLeaveTypeCommand>
{
    public UpdateLeaveTypeCommandValidator()
    {
        RuleFor(x => x.RefId).NotEmpty();
        RuleFor(x => x.Name).NotEmpty().MaximumLength(LeaveRules.MaxNameLength);
        RuleFor(x => x.InternationalName).MaximumLength(LeaveRules.MaxNameLength);
    }
}

public sealed class UpdateLeaveTypeCommandHandler(LeaveDbContext dbContext)
    : ICommandHandler<UpdateLeaveTypeCommand, Unit>
{
    public async ValueTask<Unit> Handle(UpdateLeaveTypeCommand command, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(command);

        string trimmed = command.RefId?.Trim() ?? string.Empty;
        if (!LeaveTypeRefId.TryFrom(trimmed, out LeaveTypeRefId refId))
        {
            throw new NotFoundException($"Leave type '{trimmed}' was not found.");
        }

        LeaveType entity = await dbContext.LeaveTypes
            .FirstOrDefaultAsync(x => x.ReferenceId == refId, cancellationToken)
            .ConfigureAwait(false)
            ?? throw new NotFoundException($"Leave type '{trimmed}' was not found.");

        LeaveTypeCapabilities capabilities = new(
            command.IsPaid,
            command.AllowFullDay,
            command.AllowHalfDay,
            command.AllowHour,
            command.CountWeeklyOffAsLeave,
            command.CountPublicHolidayAsLeave,
            command.RequiresAttachment,
            command.AllowNegativeBalance,
            command.IsCompOff);

        entity.Update(new UpdateLeaveTypeSpec(
            command.Name,
            command.InternationalName,
            capabilities));

        await dbContext.SaveChangesAsync(cancellationToken).ConfigureAwait(false);
        return Unit.Value;
    }
}

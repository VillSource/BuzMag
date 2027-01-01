using System.Net;
using FluentValidation;
using FSH.Framework.Core.Exceptions;
using Mediator;
using Microsoft.EntityFrameworkCore;
using Villsource.BuzMag.Leave.Contracts.v1.LeaveTypes;
using Villsource.BuzMag.Leave.Data;
using Villsource.BuzMag.Leave.Domain;
using Villsource.BuzMag.Leave.Domain.LeaveTypes;
using Villsource.BuzMag.Leave.Domain.Specs;
using Villsource.BuzMag.Leave.Domain.ValueObjects;

namespace Villsource.BuzMag.Leave.Features.v1.LeaveTypes;

public sealed class CreateLeaveTypeCommandValidator : AbstractValidator<CreateLeaveTypeCommand>
{
    public CreateLeaveTypeCommandValidator()
    {
        RuleFor(x => x.Code).NotEmpty().MaximumLength(LeaveRules.MaxCodeLength);
        RuleFor(x => x.Name).NotEmpty().MaximumLength(LeaveRules.MaxNameLength);
        RuleFor(x => x.InternationalName).MaximumLength(LeaveRules.MaxNameLength);
    }
}

public sealed class CreateLeaveTypeCommandHandler(LeaveDbContext dbContext)
    : ICommandHandler<CreateLeaveTypeCommand, string>
{
    public async ValueTask<string> Handle(CreateLeaveTypeCommand command, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(command);

        LeaveCode code = LeaveCode.From(command.Code);
        bool exists = await dbContext.LeaveTypes
            .AnyAsync(x => x.Code == code, cancellationToken)
            .ConfigureAwait(false);

        if (exists)
        {
            throw new CustomException(
                $"Leave type with code '{code.Value}' already exists.",
                [],
                HttpStatusCode.Conflict);
        }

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

        LeaveType entity = LeaveType.Create(new CreateLeaveTypeSpec(
            code,
            command.Name,
            command.InternationalName,
            capabilities));

        await dbContext.LeaveTypes.AddAsync(entity, cancellationToken).ConfigureAwait(false);
        await dbContext.SaveChangesAsync(cancellationToken).ConfigureAwait(false);
        return entity.ReferenceId.Value;
    }
}

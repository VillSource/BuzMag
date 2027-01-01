using System.Net;
using FluentValidation;
using FSH.Framework.Core.Exceptions;
using Mediator;
using Microsoft.EntityFrameworkCore;
using Villsource.BuzMag.Leave.Contracts.v1.LeaveTypes;
using Villsource.BuzMag.Leave.Data;
using Villsource.BuzMag.Leave.Domain.Identifiers;
using Villsource.BuzMag.Leave.Domain.LeaveTypes;

namespace Villsource.BuzMag.Leave.Features.v1.LeaveTypes;

public sealed class ActivateLeaveTypeCommandValidator : AbstractValidator<ActivateLeaveTypeCommand>
{
    public ActivateLeaveTypeCommandValidator() => RuleFor(x => x.RefId).NotEmpty();
}

public sealed class ActivateLeaveTypeCommandHandler(LeaveDbContext dbContext)
    : ICommandHandler<ActivateLeaveTypeCommand, Unit>
{
    public async ValueTask<Unit> Handle(ActivateLeaveTypeCommand command, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(command);

        LeaveType entity = await LeaveTypeLifecycleLookup
            .RequireTrackedAsync(dbContext, command.RefId, cancellationToken)
            .ConfigureAwait(false);

        entity.Activate();
        await dbContext.SaveChangesAsync(cancellationToken).ConfigureAwait(false);
        return Unit.Value;
    }
}

public sealed class DeactivateLeaveTypeCommandValidator : AbstractValidator<DeactivateLeaveTypeCommand>
{
    public DeactivateLeaveTypeCommandValidator() => RuleFor(x => x.RefId).NotEmpty();
}

public sealed class DeactivateLeaveTypeCommandHandler(LeaveDbContext dbContext)
    : ICommandHandler<DeactivateLeaveTypeCommand, Unit>
{
    public async ValueTask<Unit> Handle(DeactivateLeaveTypeCommand command, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(command);

        LeaveType entity = await LeaveTypeLifecycleLookup
            .RequireTrackedAsync(dbContext, command.RefId, cancellationToken)
            .ConfigureAwait(false);

        entity.Deactivate();
        await dbContext.SaveChangesAsync(cancellationToken).ConfigureAwait(false);
        return Unit.Value;
    }
}

public sealed class DeleteLeaveTypeCommandValidator : AbstractValidator<DeleteLeaveTypeCommand>
{
    public DeleteLeaveTypeCommandValidator() => RuleFor(x => x.RefId).NotEmpty();
}

public sealed class DeleteLeaveTypeCommandHandler(LeaveDbContext dbContext)
    : ICommandHandler<DeleteLeaveTypeCommand, Unit>
{
    public async ValueTask<Unit> Handle(DeleteLeaveTypeCommand command, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(command);

        LeaveType entity = await LeaveTypeLifecycleLookup
            .RequireTrackedAsync(dbContext, command.RefId, cancellationToken)
            .ConfigureAwait(false);

        bool hasRequests = await dbContext.LeaveRequests
            .AnyAsync(x => x.LeaveTypeId == entity.Id, cancellationToken)
            .ConfigureAwait(false);

        if (hasRequests)
        {
            throw new CustomException(
                $"Leave type '{entity.Code.Value}' cannot be deleted because it is referenced by existing leave requests.",
                [],
                HttpStatusCode.Conflict);
        }

        bool hasBalances = await dbContext.LeaveBalances
            .AnyAsync(x => x.LeaveTypeId == entity.Id, cancellationToken)
            .ConfigureAwait(false);

        if (hasBalances)
        {
            throw new CustomException(
                $"Leave type '{entity.Code.Value}' cannot be deleted because it is referenced by existing leave balances.",
                [],
                HttpStatusCode.Conflict);
        }

        entity.Delete(null);
        await dbContext.SaveChangesAsync(cancellationToken).ConfigureAwait(false);
        return Unit.Value;
    }
}

file static class LeaveTypeLifecycleLookup
{
    public static async Task<LeaveType> RequireTrackedAsync(
        LeaveDbContext dbContext,
        string rawRefId,
        CancellationToken cancellationToken)
    {
        string trimmed = rawRefId?.Trim() ?? string.Empty;
        if (!LeaveTypeRefId.TryFrom(trimmed, out LeaveTypeRefId refId))
        {
            throw new NotFoundException($"Leave type '{trimmed}' was not found.");
        }

        return await dbContext.LeaveTypes
            .FirstOrDefaultAsync(x => x.ReferenceId == refId, cancellationToken)
            .ConfigureAwait(false)
            ?? throw new NotFoundException($"Leave type '{trimmed}' was not found.");
    }
}

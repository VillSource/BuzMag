using FluentValidation;
using FSH.Framework.Core.Exceptions;
using Mediator;
using Microsoft.EntityFrameworkCore;
using Villsource.BuzMag.Leave.Contracts.v1.WorkflowBindings;
using Villsource.BuzMag.Leave.Data;
using Villsource.BuzMag.Leave.Domain.Identifiers;
using Villsource.BuzMag.Leave.Domain.Workflows;

namespace Villsource.BuzMag.Leave.Features.v1.WorkflowBindings;

public sealed class ActivateLeaveWorkflowBindingCommandValidator : AbstractValidator<ActivateLeaveWorkflowBindingCommand>
{
    public ActivateLeaveWorkflowBindingCommandValidator() => RuleFor(x => x.RefId).NotEmpty();
}

public sealed class ActivateLeaveWorkflowBindingCommandHandler(LeaveDbContext dbContext)
    : ICommandHandler<ActivateLeaveWorkflowBindingCommand, Unit>
{
    public ValueTask<Unit> Handle(
        ActivateLeaveWorkflowBindingCommand command,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(command);
        return WorkflowBindingLifecycleHelper.ApplyAsync(
            dbContext,
            command.RefId,
            static entity => entity.Activate(),
            cancellationToken);
    }
}

public sealed class DeactivateLeaveWorkflowBindingCommandValidator : AbstractValidator<DeactivateLeaveWorkflowBindingCommand>
{
    public DeactivateLeaveWorkflowBindingCommandValidator() => RuleFor(x => x.RefId).NotEmpty();
}

public sealed class DeactivateLeaveWorkflowBindingCommandHandler(LeaveDbContext dbContext)
    : ICommandHandler<DeactivateLeaveWorkflowBindingCommand, Unit>
{
    public ValueTask<Unit> Handle(
        DeactivateLeaveWorkflowBindingCommand command,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(command);
        return WorkflowBindingLifecycleHelper.ApplyAsync(
            dbContext,
            command.RefId,
            static entity => entity.Deactivate(),
            cancellationToken);
    }
}

public sealed class DeleteLeaveWorkflowBindingCommandValidator : AbstractValidator<DeleteLeaveWorkflowBindingCommand>
{
    public DeleteLeaveWorkflowBindingCommandValidator() => RuleFor(x => x.RefId).NotEmpty();
}

public sealed class DeleteLeaveWorkflowBindingCommandHandler(LeaveDbContext dbContext)
    : ICommandHandler<DeleteLeaveWorkflowBindingCommand, Unit>
{
    public ValueTask<Unit> Handle(
        DeleteLeaveWorkflowBindingCommand command,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(command);
        return WorkflowBindingLifecycleHelper.ApplyAsync(
            dbContext,
            command.RefId,
            static entity => entity.Delete(null),
            cancellationToken);
    }
}

internal static class WorkflowBindingLifecycleHelper
{
    public static async ValueTask<Unit> ApplyAsync(
        LeaveDbContext dbContext,
        string rawRefId,
        Action<LeaveWorkflowBinding> action,
        CancellationToken cancellationToken)
    {
        string trimmedRefId = rawRefId?.Trim() ?? string.Empty;
        if (!LeaveWorkflowBindingRefId.TryFrom(trimmedRefId, out LeaveWorkflowBindingRefId bindingRefId))
        {
            throw new NotFoundException($"Leave workflow binding '{trimmedRefId}' was not found.");
        }

        LeaveWorkflowBinding entity = await dbContext.LeaveWorkflowBindings
            .FirstOrDefaultAsync(x => x.ReferenceId == bindingRefId, cancellationToken)
            .ConfigureAwait(false)
            ?? throw new NotFoundException($"Leave workflow binding '{bindingRefId.Value}' was not found.");

        action(entity);
        await dbContext.SaveChangesAsync(cancellationToken).ConfigureAwait(false);
        return Unit.Value;
    }
}

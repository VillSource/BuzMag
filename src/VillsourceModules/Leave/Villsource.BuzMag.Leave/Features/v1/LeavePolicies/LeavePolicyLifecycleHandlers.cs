using FluentValidation;
using FSH.Framework.Core.Exceptions;
using Mediator;
using Microsoft.EntityFrameworkCore;
using Villsource.BuzMag.Leave.Contracts.v1.LeavePolicies;
using Villsource.BuzMag.Leave.Data;
using Villsource.BuzMag.Leave.Domain.Identifiers;
using Villsource.BuzMag.Leave.Domain.LeavePolicies;

namespace Villsource.BuzMag.Leave.Features.v1.LeavePolicies;

public sealed class ActivateLeavePolicyCommandValidator : AbstractValidator<ActivateLeavePolicyCommand>
{
    public ActivateLeavePolicyCommandValidator() => RuleFor(x => x.RefId).NotEmpty();
}

public sealed class ActivateLeavePolicyCommandHandler(LeaveDbContext dbContext)
    : ICommandHandler<ActivateLeavePolicyCommand, Unit>
{
    public async ValueTask<Unit> Handle(ActivateLeavePolicyCommand command, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(command);
        return await LeavePolicyLifecycleHelper
            .ApplyAsync(dbContext, command.RefId, static entity => entity.Activate(), cancellationToken)
            .ConfigureAwait(false);
    }
}

public sealed class DeactivateLeavePolicyCommandValidator : AbstractValidator<DeactivateLeavePolicyCommand>
{
    public DeactivateLeavePolicyCommandValidator() => RuleFor(x => x.RefId).NotEmpty();
}

public sealed class DeactivateLeavePolicyCommandHandler(LeaveDbContext dbContext)
    : ICommandHandler<DeactivateLeavePolicyCommand, Unit>
{
    public async ValueTask<Unit> Handle(DeactivateLeavePolicyCommand command, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(command);
        return await LeavePolicyLifecycleHelper
            .ApplyAsync(dbContext, command.RefId, static entity => entity.Deactivate(), cancellationToken)
            .ConfigureAwait(false);
    }
}

public sealed class DeleteLeavePolicyCommandValidator : AbstractValidator<DeleteLeavePolicyCommand>
{
    public DeleteLeavePolicyCommandValidator() => RuleFor(x => x.RefId).NotEmpty();
}

public sealed class DeleteLeavePolicyCommandHandler(LeaveDbContext dbContext)
    : ICommandHandler<DeleteLeavePolicyCommand, Unit>
{
    public async ValueTask<Unit> Handle(DeleteLeavePolicyCommand command, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(command);
        return await LeavePolicyLifecycleHelper
            .ApplyAsync(dbContext, command.RefId, static entity => entity.Delete(null), cancellationToken)
            .ConfigureAwait(false);
    }
}

file static class LeavePolicyLifecycleHelper
{
    public static async Task<Unit> ApplyAsync(
        LeaveDbContext dbContext,
        string rawRefId,
        Action<LeavePolicy> action,
        CancellationToken cancellationToken)
    {
        string trimmed = rawRefId?.Trim() ?? string.Empty;
        if (!LeavePolicyRefId.TryFrom(trimmed, out LeavePolicyRefId refId))
        {
            throw new NotFoundException($"Leave policy '{trimmed}' was not found.");
        }

        LeavePolicy entity = await dbContext.LeavePolicies
            .FirstOrDefaultAsync(x => x.ReferenceId == refId, cancellationToken)
            .ConfigureAwait(false)
            ?? throw new NotFoundException($"Leave policy '{refId.Value}' was not found.");

        action(entity);
        await dbContext.SaveChangesAsync(cancellationToken).ConfigureAwait(false);
        return Unit.Value;
    }
}

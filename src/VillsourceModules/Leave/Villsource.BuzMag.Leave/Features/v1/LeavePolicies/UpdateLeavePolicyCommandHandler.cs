using FluentValidation;
using FSH.Framework.Core.Exceptions;
using Mediator;
using Microsoft.EntityFrameworkCore;
using Villsource.BuzMag.Leave.Contracts.Constants;
using Villsource.BuzMag.Leave.Contracts.v1.LeavePolicies;
using Villsource.BuzMag.Leave.Data;
using Villsource.BuzMag.Leave.Domain;
using Villsource.BuzMag.Leave.Domain.Identifiers;
using Villsource.BuzMag.Leave.Domain.LeavePolicies;
using Villsource.BuzMag.Leave.Domain.Specs;
using Villsource.BuzMag.Leave.Domain.ValueObjects;

namespace Villsource.BuzMag.Leave.Features.v1.LeavePolicies;

public sealed class UpdateLeavePolicyCommandValidator : AbstractValidator<UpdateLeavePolicyCommand>
{
    public UpdateLeavePolicyCommandValidator()
    {
        RuleFor(x => x.RefId).NotEmpty();
        RuleFor(x => x.Name).NotEmpty().MaximumLength(LeaveRules.MaxNameLength);
        RuleFor(x => x.AccrualType)
            .Must(AccrualType.IsValidKey)
            .WithMessage($"AccrualType must be one of: {AccrualType.AllowedKeysDescription}.");
        RuleFor(x => x.MaxCarryOverDays).GreaterThanOrEqualTo(0m);
        RuleFor(x => x.CarryOverExpiryMonths).GreaterThan(0).When(x => x.CarryOverExpiryMonths.HasValue);
    }
}

public sealed class UpdateLeavePolicyCommandHandler(LeaveDbContext dbContext)
    : ICommandHandler<UpdateLeavePolicyCommand, Unit>
{
    public async ValueTask<Unit> Handle(UpdateLeavePolicyCommand command, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(command);

        string rawRefId = command.RefId?.Trim() ?? string.Empty;
        if (!LeavePolicyRefId.TryFrom(rawRefId, out LeavePolicyRefId refId))
        {
            throw new NotFoundException($"Leave policy '{rawRefId}' was not found.");
        }

        LeavePolicy entity = await dbContext.LeavePolicies
            .FirstOrDefaultAsync(x => x.ReferenceId == refId, cancellationToken)
            .ConfigureAwait(false)
            ?? throw new NotFoundException($"Leave policy '{refId.Value}' was not found.");

        entity.Update(new UpdateLeavePolicySpec(
            command.Name,
            AccrualType.FromKey(command.AccrualType),
            CarryOverPolicy.Create(command.MaxCarryOverDays, command.CarryOverExpiryMonths),
            command.BlockOnUnscheduledDay));

        await dbContext.SaveChangesAsync(cancellationToken).ConfigureAwait(false);
        return Unit.Value;
    }
}

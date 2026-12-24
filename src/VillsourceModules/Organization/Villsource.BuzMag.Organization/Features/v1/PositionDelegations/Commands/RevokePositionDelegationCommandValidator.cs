using FluentValidation;
using Villsource.BuzMag.Organization.Contracts.v1.PositionDelegations.Commands;
using Villsource.BuzMag.Organization.Domain.PositionDelegations;
using Villsource.Tool.UniqueKey;

namespace Villsource.BuzMag.Organization.Features.v1.PositionDelegations.Commands;

public sealed class RevokePositionDelegationCommandValidator : AbstractValidator<RevokePositionDelegationCommand>
{
    public RevokePositionDelegationCommandValidator()
    {
        RuleFor(x => x.RefId).NotEmpty().MaximumLength(VillsourceId.KeySizes);
        RuleFor(x => x.RevocationReason).MaximumLength(PositionDelegationRules.MaxReasonLength);
    }
}
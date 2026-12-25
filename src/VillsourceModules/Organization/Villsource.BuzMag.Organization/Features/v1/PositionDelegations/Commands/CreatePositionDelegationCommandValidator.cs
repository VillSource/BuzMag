using FluentValidation;
using Villsource.BuzMag.Organization.Contracts.v1.PositionDelegations.Commands;
using Villsource.BuzMag.Organization.Domain.PositionDelegations;
using Villsource.Tool.UniqueKey;

namespace Villsource.BuzMag.Organization.Features.v1.PositionDelegations.Commands;

public sealed class CreatePositionDelegationCommandValidator : AbstractValidator<CreatePositionDelegationCommand>
{
    public CreatePositionDelegationCommandValidator()
    {
        RuleFor(x => x.LegalEntityRefId).NotEmpty().MaximumLength(VillsourceId.KeySizes);
        RuleFor(x => x.DelegatorPositionRefId).NotEmpty().MaximumLength(VillsourceId.KeySizes);
        RuleFor(x => x.DelegatePositionRefId)
            .NotEmpty()
            .MaximumLength(VillsourceId.KeySizes)
            .NotEqual(x => x.DelegatorPositionRefId)
            .WithMessage("DelegatePositionRefId cannot be the same as DelegatorPositionRefId.");

        RuleFor(x => x.DelegationType)
            .NotEmpty()
            .Must(DelegationType.IsValidKey)
            .WithMessage($"DelegationType must be one of: {DelegationType.AllowedKeysDescription}.");

        RuleFor(x => x.DocumentTypeScope).MaximumLength(PositionDelegationRules.MaxDocumentTypeScopeLength);
        RuleFor(x => x.Reason).MaximumLength(PositionDelegationRules.MaxReasonLength);
        RuleFor(x => x.ValidTo).GreaterThan(x => x.ValidFrom);
    }
}
using FluentValidation;
using Villsource.BuzMag.Organization.Contracts.v1.OrganizationUnits.Commands;
using Villsource.Tool.UniqueKey;

namespace Villsource.BuzMag.Organization.Features.v1.OrganizationUnits;

public sealed class MoveOrganizationUnitCommandValidator : AbstractValidator<MoveOrganizationUnitCommand>
{
    public MoveOrganizationUnitCommandValidator()
    {
        RuleFor(x => x.RefId).NotEmpty().MaximumLength(VillsourceId.KeySizes);
        RuleFor(x => x.NewParentRefId).MaximumLength(VillsourceId.KeySizes).When(x => !string.IsNullOrWhiteSpace(x.NewParentRefId));
    }
}
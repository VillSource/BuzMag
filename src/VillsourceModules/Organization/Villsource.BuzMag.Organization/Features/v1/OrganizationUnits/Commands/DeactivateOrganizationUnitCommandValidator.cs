using FluentValidation;
using Villsource.BuzMag.Organization.Contracts.v1.OrganizationUnits.Commands;
using Villsource.Tool.UniqueKey;

namespace Villsource.BuzMag.Organization.Features.v1.OrganizationUnits;

public sealed class DeactivateOrganizationUnitCommandValidator : AbstractValidator<DeactivateOrganizationUnitCommand>
{
    public DeactivateOrganizationUnitCommandValidator()
    {
        RuleFor(x => x.RefId).NotEmpty().MaximumLength(VillsourceId.KeySizes);
    }
}
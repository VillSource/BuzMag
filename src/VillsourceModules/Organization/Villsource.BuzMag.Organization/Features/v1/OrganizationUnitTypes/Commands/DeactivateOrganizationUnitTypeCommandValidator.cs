using FluentValidation;
using Villsource.BuzMag.Organization.Contracts.v1.OrganizationUnitTypes.Commands;

namespace Villsource.BuzMag.Organization.Features.v1.OrganizationUnitTypes.Commands;

public sealed class DeactivateOrganizationUnitTypeCommandValidator : AbstractValidator<DeactivateOrganizationUnitTypeCommand>
{
    public DeactivateOrganizationUnitTypeCommandValidator()
    {
        RuleFor(x => x.RefId).NotEmpty();
    }
}

using FluentValidation;
using Villsource.BuzMag.Organization.Contracts.v1.OrganizationUnits.Queries;
using Villsource.Tool.UniqueKey;

namespace Villsource.BuzMag.Organization.Features.v1.OrganizationUnits;

public sealed class GetOrganizationUnitByRefIdQueryValidator : AbstractValidator<GetOrganizationUnitByRefIdQuery>
{
    public GetOrganizationUnitByRefIdQueryValidator()
    {
        RuleFor(x => x.RefId).NotEmpty().MaximumLength(VillsourceId.KeySizes);
    }
}
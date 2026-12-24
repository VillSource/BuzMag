using FluentValidation;
using Villsource.BuzMag.Organization.Contracts.v1.LegalEntities.Queries;
using Villsource.Tool.UniqueKey;

namespace Villsource.BuzMag.Organization.Features.v1.LegalEntities;

public sealed class GetLegalEntityByRefIdQueryValidator : AbstractValidator<GetLegalEntityByRefIdQuery>
{
    public GetLegalEntityByRefIdQueryValidator()
    {
        RuleFor(x => x.RefId).NotEmpty().MaximumLength(VillsourceId.KeySizes);
    }
}
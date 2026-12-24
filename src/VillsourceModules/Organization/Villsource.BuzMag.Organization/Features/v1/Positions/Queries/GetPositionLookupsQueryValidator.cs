using FluentValidation;
using Villsource.BuzMag.Organization.Contracts.v1.Positions.Queries;
using Villsource.Tool.UniqueKey;

namespace Villsource.BuzMag.Organization.Features.v1.Positions.Queries;

public sealed class GetPositionLookupsQueryValidator : AbstractValidator<GetPositionLookupsQuery>
{
    public GetPositionLookupsQueryValidator()
    {
        RuleFor(x => x.LegalEntityRefId).MaximumLength(VillsourceId.KeySizes)
            .When(x => !string.IsNullOrWhiteSpace(x.LegalEntityRefId));
        RuleFor(x => x.OrgUnitRefId).MaximumLength(VillsourceId.KeySizes)
            .When(x => !string.IsNullOrWhiteSpace(x.OrgUnitRefId));
    }
}
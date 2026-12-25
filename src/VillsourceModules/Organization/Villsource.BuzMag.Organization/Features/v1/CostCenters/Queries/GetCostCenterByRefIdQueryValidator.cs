using FluentValidation;
using Villsource.BuzMag.Organization.Contracts.v1.CostCenters.Queries;

namespace Villsource.BuzMag.Organization.Features.v1.CostCenters.Queries;

public sealed class GetCostCenterByRefIdQueryValidator : AbstractValidator<GetCostCenterByRefIdQuery>
{
    public GetCostCenterByRefIdQueryValidator() =>
        RuleFor(x => x.RefId).ValidRefId();
}


using FluentValidation;
using Villsource.BuzMag.Organization.Contracts.v1.PositionDelegations.Queries;
using Villsource.Tool.UniqueKey;

namespace Villsource.BuzMag.Organization.Features.v1.PositionDelegations.Queries;

public sealed class GetPositionDelegationByRefIdQueryValidator : AbstractValidator<GetPositionDelegationByRefIdQuery>
{
    public GetPositionDelegationByRefIdQueryValidator() =>
        RuleFor(x => x.RefId).NotEmpty().MaximumLength(VillsourceId.KeySizes);
}
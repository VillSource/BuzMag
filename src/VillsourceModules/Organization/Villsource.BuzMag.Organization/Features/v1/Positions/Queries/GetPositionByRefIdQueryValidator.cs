using FluentValidation;
using Villsource.BuzMag.Organization.Contracts.v1.Positions.Queries;
using Villsource.Tool.UniqueKey;

namespace Villsource.BuzMag.Organization.Features.v1.Positions.Queries;

public sealed class GetPositionByRefIdQueryValidator : AbstractValidator<GetPositionByRefIdQuery>
{
    public GetPositionByRefIdQueryValidator() =>
        RuleFor(x => x.RefId).NotEmpty().MaximumLength(VillsourceId.KeySizes);
}
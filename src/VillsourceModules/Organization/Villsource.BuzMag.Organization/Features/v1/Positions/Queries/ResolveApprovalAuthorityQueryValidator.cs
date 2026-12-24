using FluentValidation;
using Villsource.BuzMag.Organization.Contracts.v1.Positions.Queries;
using Villsource.Tool.UniqueKey;

namespace Villsource.BuzMag.Organization.Features.v1.Positions.Queries;

public sealed class ResolveApprovalAuthorityQueryValidator : AbstractValidator<ResolveApprovalAuthorityQuery>
{
    public ResolveApprovalAuthorityQueryValidator()
    {
        RuleFor(x => x.PositionRefId).NotEmpty().MaximumLength(VillsourceId.KeySizes);
        RuleFor(x => x.DocumentTypeCode).MaximumLength(50).When(x => !string.IsNullOrWhiteSpace(x.DocumentTypeCode));
    }
}

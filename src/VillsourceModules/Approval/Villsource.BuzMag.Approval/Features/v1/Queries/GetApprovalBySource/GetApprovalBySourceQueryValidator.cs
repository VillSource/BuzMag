using FluentValidation;
using Villsource.BuzMag.Approval.Contracts.v1;
using Villsource.BuzMag.Approval.Domain;

namespace Villsource.BuzMag.Approval.Features.v1.Queries.GetApprovalBySource;

public sealed class GetApprovalBySourceQueryValidator : AbstractValidator<GetApprovalBySourceQuery>
{
    public GetApprovalBySourceQueryValidator()
    {
        RuleFor(x => x.Source).NotEmpty().MaximumLength(ApprovalRules.MaxSourceLength);
        RuleFor(x => x.DocumentType).NotEmpty().MaximumLength(ApprovalRules.MaxDocTypeLength);
        RuleFor(x => x.DocumentNo).NotEmpty().MaximumLength(ApprovalRules.MaxDocNoLength);
    }
}

using FluentValidation;
using Villsource.BuzMag.Approval.Contracts.v1;
using Villsource.BuzMag.Approval.Domain;

namespace Villsource.BuzMag.Approval.Features.v1.Queries.GetApprovalDocumentDetail;

public sealed class GetApprovalDocumentDetailQueryValidator : AbstractValidator<GetApprovalDocumentDetailQuery>
{
    public GetApprovalDocumentDetailQueryValidator()
    {
        RuleFor(x => x.DocumentRefId).NotEmpty().MaximumLength(ApprovalRules.MaxRefIdLength);
    }
}

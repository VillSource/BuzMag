using FluentValidation;
using Villsource.BuzMag.Approval.Contracts.v1;
using Villsource.BuzMag.Approval.Domain;

namespace Villsource.BuzMag.Approval.Features.v1.Queries.GetAvailableApprovalActions;

public sealed class GetAvailableApprovalActionsQueryValidator : AbstractValidator<GetAvailableApprovalActionsQuery>
{
    public GetAvailableApprovalActionsQueryValidator()
    {
        RuleFor(x => x.DocumentRefId).NotEmpty().MaximumLength(ApprovalRules.MaxRefIdLength);
    }
}

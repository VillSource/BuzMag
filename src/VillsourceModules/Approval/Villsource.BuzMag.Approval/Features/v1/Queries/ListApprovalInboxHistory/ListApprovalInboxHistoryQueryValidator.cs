using FluentValidation;
using FSH.Framework.Web.Validation;
using Villsource.BuzMag.Approval.Contracts.v1;
using Villsource.BuzMag.Approval.Domain;

namespace Villsource.BuzMag.Approval.Features.v1.Queries.ListApprovalInboxHistory;

public sealed class ListApprovalInboxHistoryQueryValidator : AbstractValidator<ListApprovalInboxHistoryQuery>
{
    public ListApprovalInboxHistoryQueryValidator()
    {
        Include(new PagedQueryValidator<ListApprovalInboxHistoryQuery>());

        RuleFor(x => x.Source).MaximumLength(ApprovalRules.MaxSourceLength);
        RuleFor(x => x.DocumentType).MaximumLength(ApprovalRules.MaxDocTypeLength);
        RuleFor(x => x.Status).IsInEnum().When(x => x.Status.HasValue);
        RuleFor(x => x.ReviewStatus).IsInEnum().When(x => x.ReviewStatus.HasValue);
        RuleFor(x => x.Keyword).MaximumLength(ApprovalPagedResponseHelper.MaxKeywordLength);
    }
}

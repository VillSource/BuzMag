using FluentValidation;
using FSH.Framework.Web.Validation;
using Villsource.BuzMag.Approval.Contracts.v1;
using Villsource.BuzMag.Approval.Domain;

namespace Villsource.BuzMag.Approval.Features.v1.Queries.ListApprovalInbox;

public sealed class ListApprovalInboxQueryValidator : AbstractValidator<ListApprovalInboxQuery>
{
    public ListApprovalInboxQueryValidator()
    {
        Include(new PagedQueryValidator<ListApprovalInboxQuery>());

        RuleFor(x => x.Source).MaximumLength(ApprovalRules.MaxSourceLength);
        RuleFor(x => x.DocumentType).MaximumLength(ApprovalRules.MaxDocTypeLength);
        RuleFor(x => x.Keyword).MaximumLength(ApprovalPagedResponseHelper.MaxKeywordLength);
    }
}

using FluentValidation;
using Villsource.BuzMag.Approval.Contracts.v1;
using Villsource.BuzMag.Approval.Domain;

namespace Villsource.BuzMag.Approval.Features.v1.Commands.WithdrawApprovalDocument;

public sealed class WithdrawApprovalDocumentCommandValidator : AbstractValidator<WithdrawApprovalDocumentCommand>
{
    public WithdrawApprovalDocumentCommandValidator()
    {
        RuleFor(x => x.DocumentRefId).NotEmpty().MaximumLength(ApprovalRules.MaxRefIdLength);
        RuleFor(x => x.Reason).MaximumLength(ApprovalRules.MaxCommentLength);
    }
}

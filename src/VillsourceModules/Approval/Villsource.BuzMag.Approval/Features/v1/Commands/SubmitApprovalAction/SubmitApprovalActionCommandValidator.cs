using FluentValidation;
using Villsource.BuzMag.Approval.Contracts.v1;
using Villsource.BuzMag.Approval.Domain;

namespace Villsource.BuzMag.Approval.Features.v1.Commands.SubmitApprovalAction;

public sealed class SubmitApprovalActionCommandValidator : AbstractValidator<SubmitApprovalActionCommand>
{
    public SubmitApprovalActionCommandValidator()
    {
        RuleFor(x => x.DocumentRefId).NotEmpty().MaximumLength(ApprovalRules.MaxRefIdLength);
        RuleFor(x => x.Action).NotEmpty().MaximumLength(ApprovalRules.MaxActionLength);
        RuleFor(x => x.Comment).MaximumLength(ApprovalRules.MaxCommentLength);
        RuleFor(x => x.ReviewRefId).MaximumLength(ApprovalRules.MaxRefIdLength);
    }
}

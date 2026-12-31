using FluentValidation;
using Villsource.BuzMag.Approval.Contracts.v1;
using Villsource.BuzMag.Approval.Domain;

namespace Villsource.BuzMag.Approval.Features.v1.Commands.AddApprovalComment;

public sealed class AddApprovalCommentCommandValidator : AbstractValidator<AddApprovalCommentCommand>
{
    public AddApprovalCommentCommandValidator()
    {
        RuleFor(x => x.DocumentRefId).NotEmpty().MaximumLength(ApprovalRules.MaxRefIdLength);
        RuleFor(x => x.Comment).NotEmpty().MaximumLength(ApprovalRules.MaxCommentLength);
    }
}

using FluentValidation;
using Villsource.BuzMag.Approval.Contracts.v1;
using Villsource.BuzMag.Approval.Domain;

namespace Villsource.BuzMag.Approval.Features.v1.Queries.GetApprovalLogs;

public sealed class GetApprovalLogsQueryValidator : AbstractValidator<GetApprovalLogsQuery>
{
    public GetApprovalLogsQueryValidator()
    {
        RuleFor(x => x.DocumentRefId).NotEmpty().MaximumLength(ApprovalRules.MaxRefIdLength);
    }
}

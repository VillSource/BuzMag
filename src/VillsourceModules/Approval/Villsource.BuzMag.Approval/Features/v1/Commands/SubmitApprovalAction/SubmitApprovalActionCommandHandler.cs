using Mediator;
using Villsource.BuzMag.Approval.Contracts.v1;
using Villsource.BuzMag.Approval.Services;

namespace Villsource.BuzMag.Approval.Features.v1.Commands.SubmitApprovalAction;

public sealed class SubmitApprovalActionCommandHandler(IApprovalDecisionService approvalDecisionService)
    : ICommandHandler<SubmitApprovalActionCommand, SubmitApprovalActionResponse>
{
    public async ValueTask<SubmitApprovalActionResponse> Handle(
        SubmitApprovalActionCommand command,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(command);

        return await approvalDecisionService
            .SubmitActionAsync(command, cancellationToken)
            .ConfigureAwait(false);
    }
}

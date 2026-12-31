using Mediator;
using Villsource.BuzMag.Approval.Contracts.v1;
using Villsource.BuzMag.Approval.Services;

namespace Villsource.BuzMag.Approval.Features.v1.Commands.WithdrawApprovalDocument;

public sealed class WithdrawApprovalDocumentCommandHandler(IApprovalDecisionService approvalDecisionService)
    : ICommandHandler<WithdrawApprovalDocumentCommand, bool>
{
    public async ValueTask<bool> Handle(
        WithdrawApprovalDocumentCommand command,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(command);

        return await approvalDecisionService
            .WithdrawAsync(command.DocumentRefId, command.Reason, cancellationToken)
            .ConfigureAwait(false);
    }
}

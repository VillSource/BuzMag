using Mediator;
using Villsource.BuzMag.Approval.Contracts.Dtos;
using Villsource.BuzMag.Approval.Contracts.v1;
using Villsource.BuzMag.Approval.Services;

namespace Villsource.BuzMag.Approval.Features.v1.Commands.AddApprovalComment;

public sealed class AddApprovalCommentCommandHandler(IApprovalDecisionService approvalDecisionService)
    : ICommandHandler<AddApprovalCommentCommand, ApprovalLogItemDto>
{
    public async ValueTask<ApprovalLogItemDto> Handle(
        AddApprovalCommentCommand command,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(command);

        return await approvalDecisionService
            .AddCommentAsync(command.DocumentRefId, command.Comment, cancellationToken)
            .ConfigureAwait(false);
    }
}

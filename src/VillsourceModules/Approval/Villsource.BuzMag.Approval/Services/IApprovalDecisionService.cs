using Villsource.BuzMag.Approval.Contracts.Dtos;
using Villsource.BuzMag.Approval.Contracts.v1;

namespace Villsource.BuzMag.Approval.Services;

public interface IApprovalDecisionService
{
    Task<AvailableApprovalActionsDto> GetAvailableActionsForCurrentUserAsync(
        string documentRefId,
        CancellationToken cancellationToken = default);

    Task<SubmitApprovalActionResponse> SubmitActionAsync(
        SubmitApprovalActionCommand command,
        CancellationToken cancellationToken = default);

    Task<ApprovalLogItemDto> AddCommentAsync(
        string documentRefId,
        string comment,
        CancellationToken cancellationToken = default);

    Task<bool> WithdrawAsync(
        string documentRefId,
        string? reason,
        CancellationToken cancellationToken = default);
}

using Villsource.BuzMag.Approval.Contracts.Constants;
using Villsource.BuzMag.Approval.Contracts.Dtos;

namespace Villsource.BuzMag.Approval.Contracts.Services;

public sealed record ApprovalExecutionContextDto(
    string DocumentRefId,
    string Source,
    string DocumentType,
    string DocumentNo,
    string AnchorPersonRefId,
    string? AnchorUserId,
    string? InitiatorPersonRefId,
    string InitiatorUserId,
    bool IsOnBehalf);

public sealed record OpenApprovalStageRequest(
    string WorkflowInstanceId,
    string StageName,
    string? Instructions,
    ApprovalStageMode Mode,
    int RequiredCount,
    decimal? RequiredPercent,
    IReadOnlyList<ApproverTargetDto>? Approvers,
    IReadOnlyList<string>? Actions,
    string? ActionMetadataJson,
    IReadOnlyList<string>? ShortCircuitActions,
    bool AllowWithdrawal,
    int? DueHours,
    string? BookmarkId);

public sealed record OpenApprovalStageResult(
    string StageRefId,
    bool HasApprovers,
    int AssignedCount);

public sealed record BindStageActionTriggerRequest(
    string WorkflowInstanceId,
    string Action,
    string? ActionMetadataJson,
    string BookmarkId);

public sealed record ApprovalResumeStimulus(
    string OutcomeAction,
    bool IsCustomAction,
    string? ActorUserId,
    string? ActorPersonRefId,
    string? Comment,
    string? ActionInputJson,
    int ApprovedCount,
    int RejectedCount,
    string? AllReviewsJson);

public sealed record EscalateStageRequest(
    string WorkflowInstanceId,
    IReadOnlyList<ApproverTargetDto> FallbackApprovers,
    string Reason);

public sealed record CompleteApprovalDocumentRequest(
    string WorkflowInstanceId,
    string Outcome,
    string? Comment = null,
    string? ResultPayloadJson = null);

public interface IApprovalRuntimeBridge
{
    Task<ApprovalExecutionContextDto?> GetExecutionContextAsync(
        string workflowInstanceId,
        CancellationToken cancellationToken = default);

    Task<(bool Found, object? Value)> ReadPayloadFieldAsync(
        string workflowInstanceId,
        string path,
        PayloadValueType valueType,
        object? defaultValue = null,
        CancellationToken cancellationToken = default);

    Task<OpenApprovalStageResult> OpenStageAsync(
        OpenApprovalStageRequest request,
        CancellationToken cancellationToken = default);

    Task BindStageActionTriggerAsync(
        BindStageActionTriggerRequest request,
        CancellationToken cancellationToken = default);

    Task SetDocumentStatusAsync(
        string workflowInstanceId,
        string businessStatus,
        string? stageName = null,
        bool notifySource = true,
        CancellationToken cancellationToken = default);

    Task<bool> EscalateActiveStageAsync(
        EscalateStageRequest request,
        CancellationToken cancellationToken = default);

    Task AppendSystemLogAsync(
        string workflowInstanceId,
        string action,
        string note,
        string? dataJson = null,
        CancellationToken cancellationToken = default);

    Task SendNoticeAsync(
        string workflowInstanceId,
        NoticeRecipientKind recipientKind,
        IReadOnlyCollection<string>? customTargetUserIds,
        string title,
        string message,
        CancellationToken cancellationToken = default);

    Task CompleteDocumentAsync(
        CompleteApprovalDocumentRequest request,
        CancellationToken cancellationToken = default);

    Task HandleEngineTerminationSafetyNetAsync(
        string workflowInstanceId,
        bool isFaulted,
        bool isCancelled,
        string? reason = null,
        CancellationToken cancellationToken = default);
}

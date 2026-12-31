using System.Text.Json;
using Villsource.BuzMag.Approval.Contracts.Constants;
using Villsource.BuzMag.Approval.Contracts.Dtos;
using Villsource.BuzMag.Approval.Domain.Specs;
using Villsource.BuzMag.Approval.Domain.ValueObjects;

namespace Villsource.BuzMag.Approval.Domain.Documents;

// Temporary forwarding overloads so Phase 3 compiles cleanly; deleted in Phase 4 when Services migrate.
public sealed partial class ApprovalDocument
{
    public static ApprovalDocument Submit(
        string source,
        string documentType,
        string documentNo,
        string? sourceDocumentRefId,
        string? sourceUrl,
        int attemptNo,
        string title,
        string anchorPersonRefId,
        string? anchorUserId,
        string? anchorName,
        string? initiatorPersonRefId,
        string initiatorUserId,
        string? initiatorName,
        bool isOnBehalf,
        JsonDocument payload,
        string workflowDefinitionId,
        string workflowInstanceId,
        DateTimeOffset submittedAtUtc) =>
        Submit(SubmitApprovalDocumentSpec.Create(
            ApprovalSourceIdentity.Create(source, documentType, documentNo, sourceDocumentRefId, sourceUrl),
            attemptNo,
            title,
            ApprovalAnchor.Create(anchorPersonRefId, anchorUserId, anchorName),
            ApprovalActor.RequiredUser(initiatorUserId, initiatorPersonRefId, initiatorName),
            payload,
            ApprovalWorkflowRef.Create(workflowDefinitionId, workflowInstanceId),
            submittedAtUtc,
            isOnBehalf));

    public ApprovalStage OpenStage(
        string stageName,
        string? instructions,
        ApprovalStageMode mode,
        int requiredCount,
        decimal? requiredPercent,
        JsonDocument? shortCircuitActions,
        JsonDocument? allowedActions,
        bool allowWithdrawal,
        string? bookmarkId,
        DateTimeOffset nowUtc,
        DateTimeOffset? dueAtUtc = null) =>
        OpenStage(
            OpenApprovalStageSpec.Create(
                stageName,
                StageQuorum.Create(mode, requiredCount, requiredPercent),
                instructions,
                shortCircuitActions,
                allowedActions,
                allowWithdrawal,
                bookmarkId,
                dueAtUtc),
            nowUtc);

    public ApprovalReview AssignReviewer(
        ApprovalStage stage,
        ApproverTargetDto target,
        DateTimeOffset? dueAtUtc,
        DateTimeOffset nowUtc)
    {
        ArgumentNullException.ThrowIfNull(target);
        return AssignReviewer(
            stage,
            ReviewerAssignment.Create(
                target.UserId,
                target.DisplayName,
                target.ResolvedByRule,
                target.PersonRefId,
                target.DelegatedFromPersonRefId,
                target.DelegatedFromName),
            dueAtUtc,
            nowUtc);
    }

    public ApprovalLog AddComment(
        Guid? stageId,
        Guid? reviewId,
        string actorUserId,
        string? actorPersonRefId,
        string? actorName,
        string comment,
        DateTimeOffset nowUtc) =>
        AddComment(stageId, reviewId, ApprovalActor.RequiredUser(actorUserId, actorPersonRefId, actorName), comment, nowUtc);

    public void SetBusinessStatus(
        string businessStatus,
        string? stageName,
        string? actorUserId,
        string? actorPersonRefId,
        string? comment,
        bool notifySource,
        DateTimeOffset nowUtc) =>
        SetBusinessStatus(
            businessStatus,
            stageName,
            ApprovalActor.Optional(actorUserId, actorPersonRefId),
            comment,
            notifySource,
            nowUtc);

    public void Complete(
        string outcome,
        ApprovalDocumentStatus terminalStatus,
        string? actorUserId,
        string? actorPersonRefId,
        string? comment,
        JsonDocument? resultPayload,
        DateTimeOffset nowUtc) =>
        Complete(
            outcome,
            terminalStatus,
            ApprovalActor.Optional(actorUserId, actorPersonRefId),
            comment,
            resultPayload,
            nowUtc);

    public void Withdraw(
        string actorUserId,
        string? actorPersonRefId,
        string? actorName,
        string? reason,
        DateTimeOffset nowUtc) =>
        Withdraw(ApprovalActor.RequiredUser(actorUserId, actorPersonRefId, actorName), reason, nowUtc);

    public void Cancel(
        string? actorUserId,
        string? actorPersonRefId,
        string? actorName,
        string? reason,
        DateTimeOffset nowUtc) =>
        Cancel(ApprovalActor.Optional(actorUserId, actorPersonRefId, actorName), reason, nowUtc);

    public ApprovalLog AppendLog(
        ApprovalLogEventType eventType,
        DateTimeOffset nowUtc,
        Guid? stageId = null,
        Guid? reviewId = null,
        string? action = null,
        string? actorUserId = null,
        string? actorPersonRefId = null,
        string? actorName = null,
        string? onBehalfOfPersonRefId = null,
        string? comment = null,
        JsonDocument? data = null) =>
        AppendLog(ApprovalLogEntrySpec.Create(
            eventType,
            nowUtc,
            stageId,
            reviewId,
            action,
            ApprovalActor.Optional(actorUserId, actorPersonRefId, actorName),
            onBehalfOfPersonRefId,
            comment,
            data));
}

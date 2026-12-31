using System.Net;
using System.Text.Json;
using FSH.Framework.Core.Exceptions;
using Microsoft.Extensions.Logging;
using Villsource.BuzMag.Approval.Contracts.Constants;
using Villsource.BuzMag.Approval.Domain.Documents;
using Villsource.BuzMag.Approval.Domain.Identifiers;

namespace Villsource.BuzMag.Approval.Services;

public sealed partial class ApprovalDecisionService
{
    private static string SerializeStageReviewsSnapshot(ApprovalDocument document, ApprovalStageId stageId)
    {
        var snapshot = document.Reviews
            .Where(r => r.ApprovalStageId == stageId && r.Status == ApprovalReviewStatus.Reviewed)
            .OrderBy(r => r.ReviewedAtUtc)
            .Select(r => new
            {
                reviewRefId = r.ReferenceId.Value,
                reviewerUserId = r.ReviewerUserId,
                reviewerPersonRefId = r.ReviewerPersonRefId,
                reviewerName = r.ReviewerName,
                decision = r.Decision,
                isCustomAction = r.IsCustomAction,
                comment = r.Comment,
                actionedByUserId = r.ActionedByUserId,
                actionedByPersonRefId = r.ActionedByPersonRefId,
                reviewedAtUtc = r.ReviewedAtUtc,
            })
            .ToList();

        return JsonSerializer.Serialize(snapshot);
    }

    private static JsonDocument? ParseOptionalActionInput(string? actionInputJson, string actionName)
    {
        if (string.IsNullOrWhiteSpace(actionInputJson))
        {
            return null;
        }

        try
        {
            return JsonDocument.Parse(actionInputJson);
        }
        catch (JsonException ex)
        {
            string message = $"Invalid JSON provided in action input for action '{actionName}'.";
            throw new CustomException(message, ex, [message], HttpStatusCode.BadRequest);
        }
    }

    private sealed record DocumentStatusSnapshot(
        ApprovalDocumentStatus Status,
        string? BusinessStatus);

    [LoggerMessage(Level = LogLevel.Warning, Message = "Failed to resume Elsa bookmark {BookmarkId} for DocumentRefId={DocumentRefId}, WorkflowInstanceId={WorkflowInstanceId} (Found={BookmarkFound}, Error={ErrorMessage}).")]
    private partial void LogBookmarkResumeFailed(string documentRefId, string workflowInstanceId, string bookmarkId, bool bookmarkFound, string? errorMessage);

    [LoggerMessage(Level = LogLevel.Warning, Message = "Stage {StageRefId} on DocumentRefId={DocumentRefId} completed with outcome '{Outcome}' but no Elsa BookmarkId was bound.")]
    private partial void LogMissingBookmarkOnStageCompletion(string documentRefId, string stageRefId, string outcome);

    [LoggerMessage(Level = LogLevel.Warning, Message = "Best-effort workflow cancellation failed on withdrawal for WorkflowInstanceId={WorkflowInstanceId} (DocumentRefId={DocumentRefId}).")]
    private partial void LogCancelWorkflowWarning(string workflowInstanceId, string documentRefId, Exception ex);
}

using System.Net;
using System.Text.Json;
using FSH.Framework.Core.Context;
using FSH.Framework.Core.Exceptions;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Villsource.BuzMag.Approval.Contracts.Constants;
using Villsource.BuzMag.Approval.Contracts.Dtos;
using Villsource.BuzMag.Approval.Contracts.Services;
using Villsource.BuzMag.Approval.Contracts.v1;
using Villsource.BuzMag.Approval.Data;
using Villsource.BuzMag.Approval.Domain.Documents;
using Villsource.BuzMag.Approval.Services.Internal;
using Villsource.BuzMag.Elsa.Contracts.Services;
using Villsource.BuzMag.Organization.Contracts.Services;
using Villsource.BuzMag.Organization.Contracts.Services.Dtos;
using Villsource.BuzMag.People.Contracts.Services;
using Villsource.BuzMag.People.Contracts.Services.Dtos;

namespace Villsource.BuzMag.Approval.Services;

public sealed partial class ApprovalDecisionService(
    ApprovalDbContext dbContext,
    IWorkflowDispatchGateway workflowDispatchGateway,
    IPeopleDirectoryService peopleDirectoryService,
    IChainOfCommandService chainOfCommandService,
    ICurrentUser currentUser,
    ILogger<ApprovalDecisionService> logger) : IApprovalDecisionService
{
    public async Task<AvailableApprovalActionsDto> GetAvailableActionsForCurrentUserAsync(
        string documentRefId,
        CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(documentRefId);

        string normalizedRefId = documentRefId.Trim();
        string currentUserId = RequireCurrentUserId();

        ApprovalDocument? document = await dbContext.ApprovalDocuments
            .AsNoTracking()
            .Include(x => x.Stages)
            .Include(x => x.Reviews)
            .FirstOrDefaultAsync(x => x.ReferenceId == normalizedRefId, cancellationToken)
            .ConfigureAwait(false);

        if (document is null)
        {
            throw new NotFoundException($"Approval document '{normalizedRefId}' was not found.");
        }

        PersonDirectoryDto? callerPerson = await peopleDirectoryService
            .GetPersonByUserIdAsync(currentUserId, cancellationToken: cancellationToken)
            .ConfigureAwait(false);

        ApprovalStage? activeStage = GetActivePendingStage(document);
        ApprovalReview? matchedReview = null;

        if (!document.IsTerminal && activeStage is not null)
        {
            (matchedReview, _) = await FindCallerPendingReviewAsync(
                document,
                activeStage,
                currentUserId,
                callerPerson,
                requestedReviewRefId: null,
                cancellationToken).ConfigureAwait(false);
        }

        bool canAct = !document.IsTerminal && activeStage is not null && matchedReview is not null;
        bool canWithdraw = CanCallerWithdraw(document, activeStage, currentUserId);
        bool canComment = !document.IsTerminal &&
            (matchedReview is not null || IsDocumentParticipant(document, currentUserId));

        IReadOnlyList<ApprovalActionDefinitionDto> actions = canAct && activeStage is not null
            ? ApprovalActionMetadataHelper.ParseAllowedActions(activeStage.AllowedActions)
            : [];

        return new AvailableApprovalActionsDto(
            DocumentRefId: document.ReferenceId,
            ReviewRefId: matchedReview?.ReferenceId,
            StageRefId: activeStage?.ReferenceId,
            StageName: activeStage?.StageName,
            Instructions: activeStage?.Instructions,
            CanAct: canAct,
            CanComment: canComment,
            CanWithdraw: canWithdraw,
            Actions: actions);
    }

    public async Task<SubmitApprovalActionResponse> SubmitActionAsync(
        SubmitApprovalActionCommand command,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(command);
        ArgumentException.ThrowIfNullOrWhiteSpace(command.DocumentRefId);
        ArgumentException.ThrowIfNullOrWhiteSpace(command.Action);

        string normalizedRefId = command.DocumentRefId.Trim();
        string currentUserId = RequireCurrentUserId();

        ApprovalDocument? document = await dbContext.ApprovalDocuments
            .Include(x => x.Stages)
            .Include(x => x.Reviews)
            .FirstOrDefaultAsync(x => x.ReferenceId == normalizedRefId, cancellationToken)
            .ConfigureAwait(false);

        if (document is null)
        {
            throw new NotFoundException($"Approval document '{normalizedRefId}' was not found.");
        }

        if (document.IsTerminal)
        {
            string message = $"Approval document '{document.ReferenceId}' is already in terminal status '{document.Status}'.";
            throw new CustomException(message, [message], HttpStatusCode.Conflict);
        }

        ApprovalStage? activeStage = GetActivePendingStage(document);
        if (activeStage is null)
        {
            string message = $"Approval document '{document.ReferenceId}' has no active pending stage.";
            throw new CustomException(message, [message], HttpStatusCode.Conflict);
        }

        PersonDirectoryDto? callerPerson = await peopleDirectoryService
            .GetPersonByUserIdAsync(currentUserId, cancellationToken: cancellationToken)
            .ConfigureAwait(false);

        (ApprovalReview? matchedReview, string? onBehalfOfPersonRefId) = await FindCallerPendingReviewAsync(
            document,
            activeStage,
            currentUserId,
            callerPerson,
            command.ReviewRefId,
            cancellationToken).ConfigureAwait(false);

        if (matchedReview is null)
        {
            throw new ForbiddenException("You do not have an active review assignment for this document.");
        }

        StoredApprovalAction? storedAction = ApprovalActionMetadataHelper.TryFindStoredAction(
            activeStage.AllowedActions,
            command.Action);

        if (storedAction is null)
        {
            string message = $"Action '{command.Action}' is not allowed for stage '{activeStage.StageName}'.";
            throw new CustomException(message, [message], HttpStatusCode.BadRequest);
        }

        var actionDefinition = new ApprovalActionDefinitionDto(
            storedAction.Action,
            storedAction.IsCustom,
            storedAction.Metadata);

        ApprovalActionMetadataHelper.ValidateSubmissionAgainstMetadata(
            actionDefinition,
            command.Comment,
            command.ActionInputJson);

        using JsonDocument? actionInputDoc = ParseOptionalActionInput(command.ActionInputJson, storedAction.Action);
        DateTimeOffset nowUtc = DateTimeOffset.UtcNow;

        matchedReview.RecordDecision(
            decision: storedAction.Action,
            isCustom: storedAction.IsCustom,
            comment: command.Comment,
            actionInput: actionInputDoc,
            actorUserId: currentUserId,
            actorPersonRefId: callerPerson?.PersonRefId,
            nowUtc: nowUtc);

        string actorDisplayName = !string.IsNullOrWhiteSpace(callerPerson?.FullName)
            ? callerPerson.FullName
            : currentUser.Name ?? currentUserId;

        document.AppendLog(
            eventType: ApprovalLogEventType.ActionTaken,
            nowUtc: nowUtc,
            stageId: activeStage.Id,
            reviewId: matchedReview.Id,
            action: storedAction.Action,
            actorUserId: currentUserId,
            actorPersonRefId: callerPerson?.PersonRefId,
            actorName: actorDisplayName,
            onBehalfOfPersonRefId: onBehalfOfPersonRefId,
            comment: command.Comment,
            data: actionInputDoc);

        StageEvaluationResult evaluation = EvaluateStageCompletion(
            document,
            activeStage,
            storedAction.Action,
            nowUtc);

        if (evaluation.StageCompleted && !string.IsNullOrWhiteSpace(evaluation.WinningOutcome))
        {
            activeStage.CompleteStage(evaluation.WinningOutcome, nowUtc);
        }

        try
        {
            await dbContext.SaveChangesAsync(cancellationToken).ConfigureAwait(false);
        }
        catch (DbUpdateConcurrencyException ex)
        {
            const string conflictMessage = "This review was updated concurrently. Please refresh.";
            throw new CustomException(conflictMessage, ex, [conflictMessage], HttpStatusCode.Conflict);
        }

        if (evaluation.StageCompleted && !string.IsNullOrWhiteSpace(evaluation.WinningOutcome))
        {
            string? bookmarkId =
                ApprovalActionMetadataHelper.TryGetActionBookmarkId(activeStage.AllowedActions, evaluation.WinningOutcome)
                ?? matchedReview.BookmarkIdOverride
                ?? activeStage.BookmarkId;

            if (!string.IsNullOrWhiteSpace(bookmarkId))
            {
                string allReviewsJson = SerializeStageReviewsSnapshot(document, activeStage.Id);

                var stimulus = new ApprovalResumeStimulus(
                    OutcomeAction: evaluation.WinningOutcome,
                    IsCustomAction: !ApprovalBuiltInActions.IsBuiltIn(evaluation.WinningOutcome),
                    ActorUserId: currentUserId,
                    ActorPersonRefId: callerPerson?.PersonRefId,
                    Comment: command.Comment,
                    ActionInputJson: command.ActionInputJson,
                    ApprovedCount: evaluation.ApprovedCount,
                    RejectedCount: evaluation.RejectedCount,
                    AllReviewsJson: allReviewsJson);

                var resumeInput = new Dictionary<string, object?>(StringComparer.OrdinalIgnoreCase)
                {
                    [ApprovalWorkflowInputKeys.ResumeStimulus] = stimulus,
                };

                ResumeWorkflowBookmarkResult resumeResult = await workflowDispatchGateway
                    .ResumeBookmarkAsync(
                        new ResumeWorkflowBookmarkRequest(
                            document.WorkflowInstanceId,
                            bookmarkId,
                            resumeInput),
                        cancellationToken)
                    .ConfigureAwait(false);

                if (!resumeResult.Succeeded)
                {
                    LogBookmarkResumeFailed(
                        document.ReferenceId,
                        document.WorkflowInstanceId,
                        bookmarkId,
                        resumeResult.BookmarkFound,
                        resumeResult.ErrorMessage);
                }
            }
            else
            {
                LogMissingBookmarkOnStageCompletion(document.ReferenceId, activeStage.ReferenceId, evaluation.WinningOutcome);
            }
        }

        // Reload as no-tracking so any synchronous workflow activities triggered during ResumeBookmarkAsync
        // (e.g., CompleteApproval, SetDocumentStatus) are reflected accurately in the API response.
        DocumentStatusSnapshot? refreshed = await dbContext.ApprovalDocuments
            .AsNoTracking()
            .Where(x => x.Id == document.Id)
            .Select(x => new DocumentStatusSnapshot(x.Status, x.BusinessStatus))
            .FirstOrDefaultAsync(cancellationToken)
            .ConfigureAwait(false);

        ApprovalDocumentStatus finalStatus = refreshed?.Status ?? document.Status;
        string? finalBusinessStatus = refreshed is not null ? refreshed.BusinessStatus : document.BusinessStatus;
        bool isProcessCompleted = IsTerminalStatus(finalStatus);

        return new SubmitApprovalActionResponse(
            Applied: true,
            DocumentRefId: document.ReferenceId,
            ReviewRefId: matchedReview.ReferenceId,
            ActionTaken: storedAction.Action,
            IsCustomAction: storedAction.IsCustom,
            StageCompleted: evaluation.StageCompleted,
            DocumentStatus: finalStatus,
            BusinessStatus: finalBusinessStatus,
            IsProcessCompleted: isProcessCompleted,
            ActionedAtUtc: nowUtc);
    }

    public async Task<ApprovalLogItemDto> AddCommentAsync(
        string documentRefId,
        string comment,
        CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(documentRefId);
        ArgumentException.ThrowIfNullOrWhiteSpace(comment);

        string normalizedRefId = documentRefId.Trim();
        string currentUserId = RequireCurrentUserId();

        ApprovalDocument? document = await dbContext.ApprovalDocuments
            .Include(x => x.Stages)
            .Include(x => x.Reviews)
            .FirstOrDefaultAsync(x => x.ReferenceId == normalizedRefId, cancellationToken)
            .ConfigureAwait(false);

        if (document is null)
        {
            throw new NotFoundException($"Approval document '{normalizedRefId}' was not found.");
        }

        if (document.IsTerminal)
        {
            const string message = "Cannot add comments to a completed approval document.";
            throw new CustomException(message, [message], HttpStatusCode.BadRequest);
        }

        PersonDirectoryDto? callerPerson = await peopleDirectoryService
            .GetPersonByUserIdAsync(currentUserId, cancellationToken: cancellationToken)
            .ConfigureAwait(false);

        ApprovalStage? activeStage = GetActivePendingStage(document);
        ApprovalReview? matchedReview = null;

        if (activeStage is not null)
        {
            (matchedReview, _) = await FindCallerPendingReviewAsync(
                document,
                activeStage,
                currentUserId,
                callerPerson,
                requestedReviewRefId: null,
                cancellationToken).ConfigureAwait(false);
        }

        if (matchedReview is null && !IsDocumentParticipant(document, currentUserId))
        {
            throw new ForbiddenException("You are not authorized to comment on this approval document.");
        }

        string actorDisplayName = !string.IsNullOrWhiteSpace(callerPerson?.FullName)
            ? callerPerson.FullName
            : currentUser.Name ?? currentUserId;

        ApprovalLog log = document.AddComment(
            stageId: activeStage?.Id,
            reviewId: matchedReview?.Id,
            actorUserId: currentUserId,
            actorPersonRefId: callerPerson?.PersonRefId,
            actorName: actorDisplayName,
            comment: comment,
            nowUtc: DateTimeOffset.UtcNow);

        await dbContext.SaveChangesAsync(cancellationToken).ConfigureAwait(false);

        return ApprovalDocumentMapper.ToLogItemDto(log, activeStage?.ReferenceId, matchedReview?.ReferenceId);
    }

    public async Task<bool> WithdrawAsync(
        string documentRefId,
        string? reason,
        CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(documentRefId);

        string normalizedRefId = documentRefId.Trim();
        string currentUserId = RequireCurrentUserId();

        ApprovalDocument? document = await dbContext.ApprovalDocuments
            .Include(x => x.Stages)
            .Include(x => x.Reviews)
            .FirstOrDefaultAsync(x => x.ReferenceId == normalizedRefId, cancellationToken)
            .ConfigureAwait(false);

        if (document is null)
        {
            throw new NotFoundException($"Approval document '{normalizedRefId}' was not found.");
        }

        if (document.IsTerminal)
        {
            string message = $"Approval document '{document.ReferenceId}' is already in terminal status '{document.Status}'.";
            throw new CustomException(message, [message], HttpStatusCode.Conflict);
        }

        if (!IsSubmitterOrSubject(document, currentUserId))
        {
            throw new ForbiddenException("Only the submitter or document subject can withdraw this approval document.");
        }

        ApprovalStage? activeStage = GetActivePendingStage(document);
        if (activeStage is not null && !activeStage.AllowWithdrawal)
        {
            throw new ForbiddenException($"Withdrawal is not allowed during stage '{activeStage.StageName}'.");
        }

        PersonDirectoryDto? callerPerson = await peopleDirectoryService
            .GetPersonByUserIdAsync(currentUserId, cancellationToken: cancellationToken)
            .ConfigureAwait(false);

        string actorDisplayName = !string.IsNullOrWhiteSpace(callerPerson?.FullName)
            ? callerPerson.FullName
            : currentUser.Name ?? currentUserId;

        document.Withdraw(
            actorUserId: currentUserId,
            actorPersonRefId: callerPerson?.PersonRefId,
            actorName: actorDisplayName,
            reason: reason,
            nowUtc: DateTimeOffset.UtcNow);

        try
        {
            await dbContext.SaveChangesAsync(cancellationToken).ConfigureAwait(false);
        }
        catch (DbUpdateConcurrencyException ex)
        {
            const string conflictMessage = "This approval document was updated concurrently. Please refresh.";
            throw new CustomException(conflictMessage, ex, [conflictMessage], HttpStatusCode.Conflict);
        }

        try
        {
            await workflowDispatchGateway
                .CancelWorkflowInstanceAsync(document.WorkflowInstanceId, cancellationToken)
                .ConfigureAwait(false);
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            LogCancelWorkflowWarning(document.WorkflowInstanceId, document.ReferenceId, ex);
        }

        return true;
    }

    private async Task<(ApprovalReview? Review, string? OnBehalfOfPersonRefId)> FindCallerPendingReviewAsync(
        ApprovalDocument document,
        ApprovalStage activeStage,
        string currentUserId,
        PersonDirectoryDto? callerPerson,
        string? requestedReviewRefId,
        CancellationToken cancellationToken)
    {
        IEnumerable<ApprovalReview> query = document.Reviews.Where(
            r => r.ApprovalStageId == activeStage.Id && r.Status == ApprovalReviewStatus.Pending);

        if (!string.IsNullOrWhiteSpace(requestedReviewRefId))
        {
            string trimmedReviewRef = requestedReviewRefId.Trim();
            query = query.Where(r => string.Equals(r.ReferenceId, trimmedReviewRef, StringComparison.OrdinalIgnoreCase));
        }

        List<ApprovalReview> candidates = query.OrderBy(r => r.AssignedAtUtc).ToList();
        if (candidates.Count == 0)
        {
            return (null, null);
        }

        // 1. Direct ApprovalReview match.
        ApprovalReview? directMatch = candidates.FirstOrDefault(
            r => string.Equals(r.ReviewerUserId, currentUserId, StringComparison.OrdinalIgnoreCase));

        if (directMatch is not null)
        {
            return (directMatch, directMatch.DelegatedFromPersonRefId);
        }

        // 2. Dynamic post-open delegation fallback: verify if caller's active position currently holds
        //    delegated authority from any pending reviewer's position for this DocumentType.
        string? callerPositionRefId = callerPerson?.PrimarySeat?.PositionRefId;
        if (string.IsNullOrWhiteSpace(callerPositionRefId))
        {
            return (null, null);
        }

        IReadOnlyList<ResolvedDelegationDto> activeDelegators;
        try
        {
            activeDelegators = await chainOfCommandService
                .ResolveActiveDelegatorsAsync(
                    callerPositionRefId,
                    documentTypeCode: document.DocumentType,
                    cancellationToken: cancellationToken)
                .ConfigureAwait(false);
        }
        catch (NotFoundException)
        {
            return (null, null);
        }

        if (activeDelegators.Count == 0)
        {
            return (null, null);
        }

        List<string> delegatorPositionRefIds = activeDelegators
            .Select(d => d.DelegatorPosition.RefId)
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .ToList();

        IReadOnlyDictionary<string, IReadOnlyList<PositionIncumbentWorkerDto>> delegatorIncumbents =
            await peopleDirectoryService
                .GetIncumbentsByPositionRefIdsAsync(
                    delegatorPositionRefIds,
                    includeActing: true,
                    cancellationToken: cancellationToken)
                .ConfigureAwait(false);

        var delegatorUserIds = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        var delegatorPersonRefIds = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

        foreach (IReadOnlyList<PositionIncumbentWorkerDto> incumbents in delegatorIncumbents.Values)
        {
            foreach (WorkerDirectoryDto worker in incumbents.Select(incumbent => incumbent.Worker))
            {
                if (!string.IsNullOrWhiteSpace(worker.UserId))
                {
                    delegatorUserIds.Add(worker.UserId);
                }

                if (!string.IsNullOrWhiteSpace(worker.PersonRefId))
                {
                    delegatorPersonRefIds.Add(worker.PersonRefId);
                }
            }
        }

        ApprovalReview? delegatedMatch = candidates.FirstOrDefault(r =>
            delegatorUserIds.Contains(r.ReviewerUserId) ||
            (!string.IsNullOrWhiteSpace(r.ReviewerPersonRefId) && delegatorPersonRefIds.Contains(r.ReviewerPersonRefId)));

        return delegatedMatch is not null
            ? (delegatedMatch, delegatedMatch.ReviewerPersonRefId ?? delegatedMatch.DelegatedFromPersonRefId)
            : (null, null);
    }

    private static StageEvaluationResult EvaluateStageCompletion(
        ApprovalDocument document,
        ApprovalStage activeStage,
        string actionTaken,
        DateTimeOffset nowUtc)
    {
        // Exclude Reassigned/Expired/Cancelled reviews from earlier escalations on the same stage.
        List<ApprovalReview> activeReviews = document.Reviews
            .Where(r => r.ApprovalStageId == activeStage.Id &&
                        r.Status is ApprovalReviewStatus.Pending or ApprovalReviewStatus.Reviewed or ApprovalReviewStatus.Superseded)
            .ToList();

        List<ApprovalReview> reviewed = activeReviews
            .Where(r => r.Status == ApprovalReviewStatus.Reviewed)
            .ToList();

        List<ApprovalReview> pending = activeReviews
            .Where(r => r.Status == ApprovalReviewStatus.Pending)
            .ToList();

        int totalCount = activeReviews.Count;
        int approvedCount = reviewed.Count(r => IsPositiveDecision(r.Decision));
        int rejectedCount = reviewed.Count(r => string.Equals(r.Decision, ApprovalBuiltInActions.Reject, StringComparison.OrdinalIgnoreCase));
        int returnedCount = reviewed.Count(r => string.Equals(r.Decision, ApprovalBuiltInActions.Return, StringComparison.OrdinalIgnoreCase));
        HashSet<string> shortCircuitActions = ApprovalActionMetadataHelper.ParseStringSet(activeStage.ShortCircuitActions);

        switch (activeStage.Mode)
        {
            case ApprovalStageMode.Single:
            case ApprovalStageMode.FirstResponder:
                SupersedePending(pending, nowUtc);
                return new StageEvaluationResult(true, actionTaken, approvedCount, rejectedCount);

            case ApprovalStageMode.ParallelAll:
                if (shortCircuitActions.Contains(actionTaken))
                {
                    SupersedePending(pending, nowUtc);
                    return new StageEvaluationResult(true, actionTaken, approvedCount, rejectedCount);
                }

                if (pending.Count == 0)
                {
                    string outcome = approvedCount == reviewed.Count
                        ? ApprovalBuiltInActions.Approve
                        : SelectMostSevereNonApproveOutcome(rejectedCount, returnedCount, actionTaken);
                    return new StageEvaluationResult(true, outcome, approvedCount, rejectedCount);
                }

                return new StageEvaluationResult(false, null, approvedCount, rejectedCount);

            case ApprovalStageMode.ParallelQuorum:
            case ApprovalStageMode.ParallelPercent:
            {
                int maxRequired = Math.Max(1, totalCount);
                int requiredApprovals;
                if (activeStage.Mode == ApprovalStageMode.ParallelPercent && activeStage.RequiredPercent.HasValue)
                {
                    requiredApprovals = Math.Clamp(
                        (int)Math.Ceiling(totalCount * activeStage.RequiredPercent.Value / 100m),
                        1,
                        maxRequired);
                }
                else
                {
                    int targetCount = activeStage.RequiredCount <= 0 ? 1 : activeStage.RequiredCount;
                    requiredApprovals = Math.Clamp(targetCount, 1, maxRequired);
                }

                if (shortCircuitActions.Contains(actionTaken))
                {
                    SupersedePending(pending, nowUtc);
                    return new StageEvaluationResult(true, actionTaken, approvedCount, rejectedCount);
                }

                if (approvedCount >= requiredApprovals)
                {
                    SupersedePending(pending, nowUtc);
                    return new StageEvaluationResult(true, ApprovalBuiltInActions.Approve, approvedCount, rejectedCount);
                }

                // Quorum can no longer be reached mathematically — finish immediately to avoid deadlock.
                if (approvedCount + pending.Count < requiredApprovals)
                {
                    SupersedePending(pending, nowUtc);
                    string failureOutcome = SelectMostSevereNonApproveOutcome(rejectedCount, returnedCount, actionTaken);
                    return new StageEvaluationResult(true, failureOutcome, approvedCount, rejectedCount);
                }

                return new StageEvaluationResult(false, null, approvedCount, rejectedCount);
            }

            case ApprovalStageMode.ParallelCollectAll:
                if (pending.Count > 0)
                {
                    return new StageEvaluationResult(false, null, approvedCount, rejectedCount);
                }

                string collectAllOutcome;
                if (approvedCount > rejectedCount && returnedCount == 0)
                {
                    collectAllOutcome = ApprovalBuiltInActions.Approve;
                }
                else if (returnedCount > 0 && rejectedCount == 0)
                {
                    collectAllOutcome = ApprovalBuiltInActions.Return;
                }
                else if (rejectedCount > 0)
                {
                    collectAllOutcome = ApprovalBuiltInActions.Reject;
                }
                else
                {
                    collectAllOutcome = actionTaken;
                }

                return new StageEvaluationResult(true, collectAllOutcome, approvedCount, rejectedCount);

            default:
                SupersedePending(pending, nowUtc);
                return new StageEvaluationResult(true, actionTaken, approvedCount, rejectedCount);
        }
    }

    private static void SupersedePending(List<ApprovalReview> pendingReviews, DateTimeOffset nowUtc)
    {
        foreach (ApprovalReview review in pendingReviews)
        {
            review.MarkSuperseded(nowUtc);
        }
    }

    private static bool IsPositiveDecision(string? decision) =>
        string.Equals(decision, ApprovalBuiltInActions.Approve, StringComparison.OrdinalIgnoreCase) ||
        string.Equals(decision, ApprovalBuiltInActions.Acknowledge, StringComparison.OrdinalIgnoreCase);

    private static string SelectMostSevereNonApproveOutcome(int rejectedCount, int returnedCount, string fallbackAction)
    {
        if (rejectedCount > 0)
        {
            return ApprovalBuiltInActions.Reject;
        }

        if (returnedCount > 0)
        {
            return ApprovalBuiltInActions.Return;
        }

        return fallbackAction;
    }

    private static string SerializeStageReviewsSnapshot(ApprovalDocument document, Guid stageId)
    {
        var snapshot = document.Reviews
            .Where(r => r.ApprovalStageId == stageId && r.Status == ApprovalReviewStatus.Reviewed)
            .OrderBy(r => r.ReviewedAtUtc)
            .Select(r => new
            {
                reviewRefId = r.ReferenceId,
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

    private static ApprovalStage? GetActivePendingStage(ApprovalDocument document) =>
        document.Stages
            .Where(s => s.Status == ApprovalStageStatus.Pending)
            .OrderByDescending(s => s.StageOrder)
            .FirstOrDefault();

    private static bool IsSubmitterOrSubject(ApprovalDocument document, string userId) =>
        string.Equals(document.InitiatorUserId, userId, StringComparison.OrdinalIgnoreCase) ||
        (!string.IsNullOrWhiteSpace(document.AnchorUserId) &&
         string.Equals(document.AnchorUserId, userId, StringComparison.OrdinalIgnoreCase));

    private static bool IsDocumentParticipant(ApprovalDocument document, string userId) =>
        IsSubmitterOrSubject(document, userId) ||
        document.Reviews.Any(r =>
            string.Equals(r.ReviewerUserId, userId, StringComparison.OrdinalIgnoreCase) ||
            (!string.IsNullOrWhiteSpace(r.ActionedByUserId) &&
             string.Equals(r.ActionedByUserId, userId, StringComparison.OrdinalIgnoreCase)));

    private static bool CanCallerWithdraw(ApprovalDocument document, ApprovalStage? activeStage, string userId) =>
        !document.IsTerminal &&
        IsSubmitterOrSubject(document, userId) &&
        (activeStage is null || activeStage.AllowWithdrawal);

    private static bool IsTerminalStatus(ApprovalDocumentStatus status) =>
        status is ApprovalDocumentStatus.Approved
            or ApprovalDocumentStatus.Rejected
            or ApprovalDocumentStatus.Returned
            or ApprovalDocumentStatus.Withdrawn
            or ApprovalDocumentStatus.Cancelled
            or ApprovalDocumentStatus.Faulted;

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

    private string RequireCurrentUserId()
    {
        if (!currentUser.IsAuthenticated())
        {
            throw new ForbiddenException("An authenticated user is required to perform approval actions.");
        }

        Guid userId = currentUser.GetUserId();
        if (userId == Guid.Empty)
        {
            throw new ForbiddenException("Current user identifier could not be resolved.");
        }

        return userId.ToString();
    }

    private sealed record StageEvaluationResult(
        bool StageCompleted,
        string? WinningOutcome,
        int ApprovedCount,
        int RejectedCount);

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

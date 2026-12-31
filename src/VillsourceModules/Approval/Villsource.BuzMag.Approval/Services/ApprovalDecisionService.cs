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
using Villsource.BuzMag.Approval.Domain.Evaluation;
using Villsource.BuzMag.Approval.Domain.Identifiers;
using Villsource.BuzMag.Approval.Domain.Specs;
using Villsource.BuzMag.Approval.Domain.ValueObjects;
using Villsource.BuzMag.Approval.Services.Internal;
using Villsource.BuzMag.Elsa.Contracts.Services;
using Villsource.BuzMag.Organization.Contracts.Services;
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

        string currentUserId = RequireCurrentUserId();
        ApprovalDocumentRefId docRefId = ParseDocumentRefIdOrThrowNotFound(documentRefId);
        ApprovalDocument document = await LoadDocumentOrThrowAsync(
            docRefId,
            asNoTracking: true,
            cancellationToken).ConfigureAwait(false);

        PersonDirectoryDto? callerPerson = await peopleDirectoryService
            .GetPersonByUserIdAsync(currentUserId, cancellationToken: cancellationToken)
            .ConfigureAwait(false);

        ApprovalStage? activeStage = document.GetActivePendingStage();
        ApprovalReview? matchedReview = await FindActiveStageReviewIfOpenAsync(
            document,
            activeStage,
            currentUserId,
            callerPerson,
            cancellationToken).ConfigureAwait(false);

        return BuildAvailableActionsDto(document, activeStage, matchedReview, currentUserId);
    }

    public async Task<SubmitApprovalActionResponse> SubmitActionAsync(
        SubmitApprovalActionCommand command,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(command);
        ArgumentException.ThrowIfNullOrWhiteSpace(command.DocumentRefId);
        ArgumentException.ThrowIfNullOrWhiteSpace(command.Action);

        string currentUserId = RequireCurrentUserId();
        ApprovalDocumentRefId docRefId = ParseDocumentRefIdOrThrowNotFound(command.DocumentRefId);
        (ApprovalDocument document, ApprovalStage activeStage) = await LoadActiveDocumentAndStageAsync(
            docRefId,
            cancellationToken).ConfigureAwait(false);

        AuthorizedReviewContext reviewContext = await ResolveAuthorizedReviewAsync(
            document,
            activeStage,
            currentUserId,
            command.ReviewRefId,
            cancellationToken).ConfigureAwait(false);

        StoredApprovalAction storedAction = ValidateAndResolveAction(activeStage, command);

        (StageEvaluationOutcome evaluation, DateTimeOffset nowUtc) = await RecordDecisionAndPersistAsync(
            document,
            activeStage,
            reviewContext,
            storedAction,
            command,
            currentUserId,
            cancellationToken).ConfigureAwait(false);

        await ResumeBookmarkIfStageCompletedAsync(
            document,
            activeStage,
            reviewContext,
            evaluation,
            command,
            currentUserId,
            cancellationToken).ConfigureAwait(false);

        return await BuildSubmitActionResponseAsync(
            document,
            reviewContext.Review,
            storedAction,
            evaluation,
            nowUtc,
            cancellationToken).ConfigureAwait(false);
    }

    public async Task<ApprovalLogItemDto> AddCommentAsync(
        string documentRefId,
        string comment,
        CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(documentRefId);
        ArgumentException.ThrowIfNullOrWhiteSpace(comment);

        string currentUserId = RequireCurrentUserId();
        ApprovalDocumentRefId docRefId = ParseDocumentRefIdOrThrowNotFound(documentRefId);
        ApprovalDocument document = await LoadDocumentOrThrowAsync(
            docRefId,
            asNoTracking: false,
            cancellationToken).ConfigureAwait(false);

        if (document.IsTerminal)
        {
            const string message = "Cannot add comments to a completed approval document.";
            throw new CustomException(message, [message], HttpStatusCode.BadRequest);
        }

        CommentActorContext actorContext = await EnsureCallerCanCommentAsync(
            document,
            currentUserId,
            cancellationToken).ConfigureAwait(false);

        ApprovalActor actor = ApprovalActor.RequiredUser(
            currentUserId,
            actorContext.ActorPersonRefId,
            actorContext.ActorDisplayName);

        ApprovalLog log = document.AddComment(
            stageId: actorContext.ActiveStage?.Id,
            reviewId: actorContext.MatchedReview?.Id,
            actor: actor,
            comment: comment,
            nowUtc: DateTimeOffset.UtcNow);

        await dbContext.SaveChangesAsync(cancellationToken).ConfigureAwait(false);

        return ApprovalDocumentMapper.ToLogItemDto(
            log,
            actorContext.ActiveStage?.ReferenceId,
            actorContext.MatchedReview?.ReferenceId);
    }

    public async Task<bool> WithdrawAsync(
        string documentRefId,
        string? reason,
        CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(documentRefId);

        string currentUserId = RequireCurrentUserId();
        ApprovalDocumentRefId docRefId = ParseDocumentRefIdOrThrowNotFound(documentRefId);
        ApprovalDocument document = await LoadDocumentOrThrowAsync(
            docRefId,
            asNoTracking: false,
            cancellationToken).ConfigureAwait(false);

        EnsureNotTerminalConflict(document);
        EnsureCallerCanWithdraw(document, currentUserId);

        PersonDirectoryDto? callerPerson = await peopleDirectoryService
            .GetPersonByUserIdAsync(currentUserId, cancellationToken: cancellationToken)
            .ConfigureAwait(false);

        ApprovalActor actor = ApprovalActor.RequiredUser(
            currentUserId,
            callerPerson?.PersonRefId,
            ResolveActorDisplayName(callerPerson, currentUserId));

        document.Withdraw(actor, reason, DateTimeOffset.UtcNow);

        await SaveChangesOrThrowConflictAsync(
            "This approval document was updated concurrently. Please refresh.",
            cancellationToken).ConfigureAwait(false);

        await TryCancelWorkflowBestEffortAsync(
            document.WorkflowInstanceId,
            document.ReferenceId.Value,
            cancellationToken).ConfigureAwait(false);

        return true;
    }

    private static ApprovalDocumentRefId ParseDocumentRefIdOrThrowNotFound(string rawRefId)
    {
        string normalized = rawRefId.Trim();
        return ApprovalDocumentRefId.TryFrom(normalized, out ApprovalDocumentRefId docRefId)
            ? docRefId
            : throw new NotFoundException($"Approval document '{normalized}' was not found.");
    }

    private async Task<ApprovalDocument> LoadDocumentOrThrowAsync(
        ApprovalDocumentRefId docRefId,
        bool asNoTracking,
        CancellationToken cancellationToken)
    {
        IQueryable<ApprovalDocument> query = dbContext.ApprovalDocuments;
        if (asNoTracking)
        {
            query = query.AsNoTracking();
        }

        ApprovalDocument? document = await query
            .Include(x => x.Stages)
            .Include(x => x.Reviews)
            .FirstOrDefaultAsync(x => x.ReferenceId == docRefId, cancellationToken)
            .ConfigureAwait(false);

        return document ?? throw new NotFoundException($"Approval document '{docRefId}' was not found.");
    }

    private async Task<(ApprovalDocument Document, ApprovalStage ActiveStage)> LoadActiveDocumentAndStageAsync(
        ApprovalDocumentRefId docRefId,
        CancellationToken cancellationToken)
    {
        ApprovalDocument document = await LoadDocumentOrThrowAsync(
            docRefId,
            asNoTracking: false,
            cancellationToken).ConfigureAwait(false);

        EnsureNotTerminalConflict(document);

        ApprovalStage? activeStage = document.GetActivePendingStage();
        if (activeStage is null)
        {
            string message = $"Approval document '{document.ReferenceId}' has no active pending stage.";
            throw new CustomException(message, [message], HttpStatusCode.Conflict);
        }

        return (document, activeStage);
    }

    private static void EnsureNotTerminalConflict(ApprovalDocument document)
    {
        if (document.IsTerminal)
        {
            string message = $"Approval document '{document.ReferenceId}' is already in terminal status '{document.Status}'.";
            throw new CustomException(message, [message], HttpStatusCode.Conflict);
        }
    }

    private static StoredApprovalAction ValidateAndResolveAction(
        ApprovalStage activeStage,
        SubmitApprovalActionCommand command)
    {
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

        return storedAction;
    }

    private async Task<(StageEvaluationOutcome Evaluation, DateTimeOffset NowUtc)> RecordDecisionAndPersistAsync(
        ApprovalDocument document,
        ApprovalStage activeStage,
        AuthorizedReviewContext reviewContext,
        StoredApprovalAction storedAction,
        SubmitApprovalActionCommand command,
        string currentUserId,
        CancellationToken cancellationToken)
    {
        using JsonDocument? actionInputDoc = ParseOptionalActionInput(command.ActionInputJson, storedAction.Action);
        DateTimeOffset nowUtc = DateTimeOffset.UtcNow;

        ApprovalActor actor = ApprovalActor.RequiredUser(
            currentUserId,
            reviewContext.CallerPerson?.PersonRefId,
            ResolveActorDisplayName(reviewContext.CallerPerson, currentUserId));

        ReviewDecisionSpec decisionSpec = ReviewDecisionSpec.Create(
            decision: storedAction.Action,
            isCustomAction: storedAction.IsCustom,
            actor: actor,
            comment: command.Comment,
            actionInput: actionInputDoc,
            onBehalfOfPersonRefId: reviewContext.OnBehalfOfPersonRefId);

        StageEvaluationOutcome evaluation = document.RecordReviewDecision(
            activeStage,
            reviewContext.Review,
            decisionSpec,
            nowUtc);

        await SaveChangesOrThrowConflictAsync(
            "This review was updated concurrently. Please refresh.",
            cancellationToken).ConfigureAwait(false);

        return (evaluation, nowUtc);
    }

    private async Task SaveChangesOrThrowConflictAsync(
        string conflictMessage,
        CancellationToken cancellationToken)
    {
        try
        {
            await dbContext.SaveChangesAsync(cancellationToken).ConfigureAwait(false);
        }
        catch (DbUpdateConcurrencyException ex)
        {
            throw new CustomException(conflictMessage, ex, [conflictMessage], HttpStatusCode.Conflict);
        }
    }

    private async Task ResumeBookmarkIfStageCompletedAsync(
        ApprovalDocument document,
        ApprovalStage activeStage,
        AuthorizedReviewContext reviewContext,
        StageEvaluationOutcome evaluation,
        SubmitApprovalActionCommand command,
        string currentUserId,
        CancellationToken cancellationToken)
    {
        if (!evaluation.HasWinningOutcome)
        {
            return;
        }

        string winningOutcome = evaluation.WinningOutcome!;
        string? bookmarkId = ResolveStageBookmarkId(activeStage, reviewContext.Review, winningOutcome);
        if (string.IsNullOrWhiteSpace(bookmarkId))
        {
            LogMissingBookmarkOnStageCompletion(document.ReferenceId.Value, activeStage.ReferenceId.Value, winningOutcome);
            return;
        }

        string allReviewsJson = SerializeStageReviewsSnapshot(document, activeStage.Id);
        var stimulus = new ApprovalResumeStimulus(
            OutcomeAction: winningOutcome,
            IsCustomAction: !ApprovalBuiltInActions.IsBuiltIn(winningOutcome),
            ActorUserId: currentUserId,
            ActorPersonRefId: reviewContext.CallerPerson?.PersonRefId,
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
                document.ReferenceId.Value,
                document.WorkflowInstanceId,
                bookmarkId,
                resumeResult.BookmarkFound,
                resumeResult.ErrorMessage);
        }
    }

    private async Task<SubmitApprovalActionResponse> BuildSubmitActionResponseAsync(
        ApprovalDocument document,
        ApprovalReview matchedReview,
        StoredApprovalAction storedAction,
        StageEvaluationOutcome evaluation,
        DateTimeOffset nowUtc,
        CancellationToken cancellationToken)
    {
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
        bool isProcessCompleted = ApprovalDocument.IsTerminalStatus(finalStatus);

        return new SubmitApprovalActionResponse(
            Applied: true,
            DocumentRefId: document.ReferenceId.Value,
            ReviewRefId: matchedReview.ReferenceId.Value,
            ActionTaken: storedAction.Action,
            IsCustomAction: storedAction.IsCustom,
            StageCompleted: evaluation.StageCompleted,
            DocumentStatus: finalStatus,
            BusinessStatus: finalBusinessStatus,
            IsProcessCompleted: isProcessCompleted,
            ActionedAtUtc: nowUtc);
    }

    private async Task TryCancelWorkflowBestEffortAsync(
        string workflowInstanceId,
        string documentRefId,
        CancellationToken cancellationToken)
    {
        try
        {
            await workflowDispatchGateway
                .CancelWorkflowInstanceAsync(workflowInstanceId, cancellationToken)
                .ConfigureAwait(false);
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            LogCancelWorkflowWarning(workflowInstanceId, documentRefId, ex);
        }
    }

    private static string? ResolveStageBookmarkId(
        ApprovalStage activeStage,
        ApprovalReview matchedReview,
        string winningOutcome) =>
        ApprovalActionMetadataHelper.TryGetActionBookmarkId(activeStage.AllowedActions, winningOutcome)
        ?? matchedReview.BookmarkIdOverride
        ?? activeStage.BookmarkId;

    private static AvailableApprovalActionsDto BuildAvailableActionsDto(
        ApprovalDocument document,
        ApprovalStage? activeStage,
        ApprovalReview? matchedReview,
        string currentUserId)
    {
        bool canAct = CanActOnStage(document, activeStage, matchedReview);
        bool canWithdraw = document.CanWithdraw(currentUserId);
        bool canComment = CanCommentOnDocument(document, matchedReview, currentUserId);
        IReadOnlyList<ApprovalActionDefinitionDto> actions = ResolveAvailableActionDefinitions(canAct, activeStage);

        return new AvailableApprovalActionsDto(
            DocumentRefId: document.ReferenceId.Value,
            ReviewRefId: matchedReview?.ReferenceId.Value,
            StageRefId: activeStage?.ReferenceId.Value,
            StageName: activeStage?.StageName,
            Instructions: activeStage?.Instructions,
            CanAct: canAct,
            CanComment: canComment,
            CanWithdraw: canWithdraw,
            Actions: actions);
    }

    private static bool CanActOnStage(
        ApprovalDocument document,
        ApprovalStage? activeStage,
        ApprovalReview? matchedReview) =>
        !document.IsTerminal && activeStage is not null && matchedReview is not null;

    private static bool CanCommentOnDocument(
        ApprovalDocument document,
        ApprovalReview? matchedReview,
        string currentUserId) =>
        !document.IsTerminal &&
        (matchedReview is not null || document.IsParticipant(currentUserId));

    private static IReadOnlyList<ApprovalActionDefinitionDto> ResolveAvailableActionDefinitions(
        bool canAct,
        ApprovalStage? activeStage) =>
        canAct && activeStage is not null
            ? ApprovalActionMetadataHelper.ParseAllowedActions(activeStage.AllowedActions)
            : [];

    private string ResolveActorDisplayName(PersonDirectoryDto? callerPerson, string currentUserId)
    {
        if (callerPerson is not null && !string.IsNullOrWhiteSpace(callerPerson.FullName))
        {
            return callerPerson.FullName;
        }

        return currentUser.Name ?? currentUserId;
    }
}

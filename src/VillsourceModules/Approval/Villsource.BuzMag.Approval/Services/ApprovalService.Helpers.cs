using System.Diagnostics.CodeAnalysis;
using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Npgsql;
using Villsource.BuzMag.Approval.Contracts.Constants;
using Villsource.BuzMag.Approval.Contracts.Dtos;
using Villsource.BuzMag.Approval.Contracts.Services;
using Villsource.BuzMag.Approval.Domain.Documents;
using Villsource.BuzMag.Approval.Services.Internal;
using Villsource.BuzMag.Elsa.Contracts.Services;
using Villsource.BuzMag.People.Contracts.Services.Dtos;
using Villsource.Tool.UniqueKey;

namespace Villsource.BuzMag.Approval.Services;

public sealed partial class ApprovalService
{
    private static (ValidatedSubmitInput? Input, SubmitApprovalResult? Error) ValidateSubmitRequest(
        SubmitApprovalRequest request)
    {
        if (string.IsNullOrWhiteSpace(request.WorkflowDefinitionId))
        {
            return (null, SubmitApprovalResult.Failure("INVALID_REQUEST", "WorkflowDefinitionId is required."));
        }

        if (!IsSourceRefValid(request.SourceRef))
        {
            return (null, SubmitApprovalResult.Failure("INVALID_REQUEST", "SourceRef (Source, DocumentType, DocumentNo) is required."));
        }

        if (request.Actors is null || string.IsNullOrWhiteSpace(request.Actors.AnchorPersonRefId))
        {
            return (null, SubmitApprovalResult.Failure("INVALID_REQUEST", "AnchorPersonRefId is required."));
        }

        if (request.Payload is null)
        {
            return (null, SubmitApprovalResult.Failure("INVALID_REQUEST", "Payload is required."));
        }

        string documentType = request.SourceRef!.DocumentType.Trim();
        string documentNo = request.SourceRef.DocumentNo.Trim();
        string title = !string.IsNullOrWhiteSpace(request.Title)
            ? request.Title.Trim()
            : $"{documentType} {documentNo}";

        var validated = new ValidatedSubmitInput(
            WorkflowDefinitionId: request.WorkflowDefinitionId.Trim(),
            Source: request.SourceRef.Source.Trim(),
            DocumentType: documentType,
            DocumentNo: documentNo,
            SourceDocumentRefId: request.SourceRef.SourceDocumentRefId,
            SourceUrl: request.SourceRef.SourceUrl,
            Title: title,
            AnchorPersonRefId: request.Actors.AnchorPersonRefId.Trim(),
            SuppliedAnchorUserId: NormalizeOptional(request.Actors.AnchorUserId),
            SuppliedInitiatorUserId: NormalizeOptional(request.Actors.InitiatorUserId),
            SuppliedInitiatorPersonRefId: request.Actors.InitiatorPersonRefId,
            Payload: request.Payload);

        return (validated, null);
    }

    private static bool IsSourceRefValid(ApprovalSourceRef? sourceRef) =>
        sourceRef is not null &&
        !string.IsNullOrWhiteSpace(sourceRef.Source) &&
        !string.IsNullOrWhiteSpace(sourceRef.DocumentType) &&
        !string.IsNullOrWhiteSpace(sourceRef.DocumentNo);

    private static string? NormalizeOptional(string? value) =>
        string.IsNullOrWhiteSpace(value) ? null : value.Trim();

    private void WarnIfUnregisteredDocumentType(ValidatedSubmitInput input)
    {
        if (documentTypeRegistry is not null && !documentTypeRegistry.Exists(input.DocumentType))
        {
            LogUnregisteredDocumentType(input.DocumentType, input.Source, input.DocumentNo);
        }
    }

    private async Task<(ResolvedSubmitActors? Actors, SubmitApprovalResult? Error)> ResolveSubmitActorsAsync(
        ValidatedSubmitInput input,
        CancellationToken cancellationToken)
    {
        PersonDirectoryDto? anchorPerson = await peopleDirectoryService
            .GetPersonByRefIdAsync(input.AnchorPersonRefId, cancellationToken: cancellationToken)
            .ConfigureAwait(false);

        string? anchorUserId = input.SuppliedAnchorUserId ?? anchorPerson?.UserId;
        string anchorName = FallbackIfBlank(anchorPerson?.FullName, input.AnchorPersonRefId);

        string? initiatorUserId = input.SuppliedInitiatorUserId ?? ResolveCurrentUserId() ?? anchorUserId;
        if (string.IsNullOrWhiteSpace(initiatorUserId))
        {
            return (null, SubmitApprovalResult.Failure("INITIATOR_REQUIRED", "InitiatorUserId could not be resolved."));
        }

        (string? initiatorPersonRefId, string? initiatorName) = await ResolveInitiatorMetadataAsync(
            input.SuppliedInitiatorPersonRefId,
            initiatorUserId,
            input.AnchorPersonRefId,
            anchorName,
            cancellationToken).ConfigureAwait(false);

        bool isOnBehalf = ComputeIsOnBehalf(
            initiatorPersonRefId,
            input.AnchorPersonRefId,
            initiatorUserId,
            anchorUserId);

        var actors = new ResolvedSubmitActors(
            AnchorUserId: anchorUserId,
            AnchorName: anchorName,
            InitiatorPersonRefId: initiatorPersonRefId,
            InitiatorUserId: initiatorUserId,
            InitiatorName: initiatorName,
            IsOnBehalf: isOnBehalf);

        return (actors, null);
    }

    private static string FallbackIfBlank(string? value, string fallback) =>
        string.IsNullOrWhiteSpace(value) ? fallback : value;

    private static bool ComputeIsOnBehalf(
        string? initiatorPersonRefId,
        string anchorPersonRefId,
        string initiatorUserId,
        string? anchorUserId) =>
        initiatorPersonRefId is not null
            ? !string.Equals(initiatorPersonRefId, anchorPersonRefId, StringComparison.OrdinalIgnoreCase)
            : anchorUserId is not null && !string.Equals(initiatorUserId, anchorUserId, StringComparison.OrdinalIgnoreCase);

    private IQueryable<ApprovalDocument> QueryBySource(string source, string documentType, string documentNo) =>
        dbContext.ApprovalDocuments
            .Where(x => x.Source == source && x.DocumentType == documentType && x.DocumentNo == documentNo);

    private async Task<(int AttemptNo, SubmitApprovalResult? Error)> TryReserveNextAttemptAsync(
        ValidatedSubmitInput input,
        CancellationToken cancellationToken)
    {
        bool hasActiveDuplicate = await QueryBySource(input.Source, input.DocumentType, input.DocumentNo)
            .AsNoTracking()
            .AnyAsync(
                x => x.Status == ApprovalDocumentStatus.Submitted || x.Status == ApprovalDocumentStatus.InReview,
                cancellationToken)
            .ConfigureAwait(false);

        if (hasActiveDuplicate)
        {
            return (0, SubmitApprovalResult.Failure(
                "ACTIVE_APPROVAL_EXISTS",
                $"An active approval already exists for {input.Source}/{input.DocumentType}/{input.DocumentNo}."));
        }

        int? maxAttempt = await QueryBySource(input.Source, input.DocumentType, input.DocumentNo)
            .AsNoTracking()
            .MaxAsync(x => (int?)x.AttemptNo, cancellationToken)
            .ConfigureAwait(false);

        return ((maxAttempt ?? 0) + 1, null);
    }

    private async Task<SubmitApprovalResult> PersistAndDispatchAsync(
        ValidatedSubmitInput input,
        ResolvedSubmitActors actors,
        int attemptNo,
        CancellationToken cancellationToken)
    {
        string instanceId = VillsourceId.Key;
        string correlationId = BuildCorrelationId(input, attemptNo);

        ApprovalDocument document = ApprovalDocument.Submit(
            source: input.Source,
            documentType: input.DocumentType,
            documentNo: input.DocumentNo,
            sourceDocumentRefId: input.SourceDocumentRefId,
            sourceUrl: input.SourceUrl,
            attemptNo: attemptNo,
            title: input.Title,
            anchorPersonRefId: input.AnchorPersonRefId,
            anchorUserId: actors.AnchorUserId,
            anchorName: actors.AnchorName,
            initiatorPersonRefId: actors.InitiatorPersonRefId,
            initiatorUserId: actors.InitiatorUserId,
            initiatorName: actors.InitiatorName,
            isOnBehalf: actors.IsOnBehalf,
            payload: input.Payload,
            workflowDefinitionId: input.WorkflowDefinitionId,
            workflowInstanceId: instanceId,
            submittedAtUtc: DateTimeOffset.UtcNow);

        // CRITICAL ORDERING: persist ApprovalDocument with PreferredInstanceId BEFORE calling
        // DispatchLatestPublishedAsync so synchronous start activities can query it immediately.
        SubmitApprovalResult? saveError = await TrySaveSubmittedDocumentAsync(document, input, cancellationToken)
            .ConfigureAwait(false);
        if (saveError is not null)
        {
            return saveError;
        }

        Dictionary<string, object?> workflowInput = BuildWorkflowInput(document, input.Payload);

        DispatchWorkflowResult dispatchResult = await workflowDispatchGateway
            .DispatchLatestPublishedAsync(
                new DispatchWorkflowRequest(
                    WorkflowDefinitionId: input.WorkflowDefinitionId,
                    CorrelationId: correlationId,
                    Input: workflowInput,
                    PreferredInstanceId: instanceId),
                cancellationToken)
            .ConfigureAwait(false);

        if (!dispatchResult.Succeeded)
        {
            string failureMessage = dispatchResult.ErrorMessage ?? "Failed to dispatch workflow.";
            await MarkDispatchedDocumentFaultedAsync(document.Id, failureMessage, cancellationToken)
                .ConfigureAwait(false);
            return SubmitApprovalResult.Failure("WORKFLOW_DISPATCH_FAILED", failureMessage);
        }

        string resolvedInstanceId = dispatchResult.WorkflowInstanceId ?? instanceId;
        LogApprovalSubmitted(document.ReferenceId, input.Source, input.DocumentType, input.DocumentNo, attemptNo, resolvedInstanceId);

        return SubmitApprovalResult.Success(
            documentRefId: document.ReferenceId,
            attemptNo: attemptNo,
            workflowInstanceId: resolvedInstanceId,
            correlationId: correlationId);
    }

    private async Task<SubmitApprovalResult?> TrySaveSubmittedDocumentAsync(
        ApprovalDocument document,
        ValidatedSubmitInput input,
        CancellationToken cancellationToken)
    {
        dbContext.ApprovalDocuments.Add(document);

        try
        {
            await dbContext.SaveChangesAsync(cancellationToken).ConfigureAwait(false);
            return null;
        }
        catch (DbUpdateException ex) when (IsUniqueConstraintViolation(ex))
        {
            dbContext.Entry(document).State = EntityState.Detached;
            LogDuplicateActiveSubmission(input.Source, input.DocumentType, input.DocumentNo, ex);
            return SubmitApprovalResult.Failure(
                "ACTIVE_APPROVAL_EXISTS",
                $"An active approval already exists for {input.Source}/{input.DocumentType}/{input.DocumentNo}.");
        }
    }

    [SuppressMessage("Globalization", "CA1308:Normalize strings to uppercase", Justification = "Correlation ID convention uses lowercase source and documentType segments.")]
    private static string BuildCorrelationId(ValidatedSubmitInput input, int attemptNo) =>
        $"{input.Source.ToLowerInvariant()}:{input.DocumentType.ToLowerInvariant()}:{input.DocumentNo}:{attemptNo}";

    private static Dictionary<string, object?> BuildWorkflowInput(ApprovalDocument document, JsonDocument payload) =>
        new(StringComparer.OrdinalIgnoreCase)
        {
            [ApprovalWorkflowInputKeys.DocumentRefId] = document.ReferenceId,
            [ApprovalWorkflowInputKeys.Source] = document.Source,
            [ApprovalWorkflowInputKeys.DocumentType] = document.DocumentType,
            [ApprovalWorkflowInputKeys.DocumentNo] = document.DocumentNo,
            [ApprovalWorkflowInputKeys.AnchorPersonRefId] = document.AnchorPersonRefId,
            [ApprovalWorkflowInputKeys.InitiatorPersonRefId] = document.InitiatorPersonRefId,
            [ApprovalWorkflowInputKeys.IsOnBehalf] = document.IsOnBehalf,
            [ApprovalWorkflowInputKeys.Payload] = ApprovalPayloadHelper.ToElsaCompatibleObject(payload.RootElement),
        };

    private async Task<(string? ActorUserId, string? ActorPersonRefId, string? ActorName)> ResolveCancelActorAsync(
        string? actorUserId,
        CancellationToken cancellationToken)
    {
        string? resolvedActorUserId = NormalizeOptional(actorUserId) ?? ResolveCurrentUserId();
        string? actorPersonRefId = null;
        string? actorName = currentUser.Name;

        if (!string.IsNullOrWhiteSpace(resolvedActorUserId))
        {
            PersonDirectoryDto? actorPerson = await peopleDirectoryService
                .GetPersonByUserIdAsync(resolvedActorUserId, cancellationToken: cancellationToken)
                .ConfigureAwait(false);

            actorPersonRefId = actorPerson?.PersonRefId;
            if (!string.IsNullOrWhiteSpace(actorPerson?.FullName))
            {
                actorName = actorPerson.FullName;
            }
        }

        return (resolvedActorUserId, actorPersonRefId, actorName);
    }

    private async Task TryCancelWorkflowInstanceAsync(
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

    private string? ResolveCurrentUserId()
    {
        if (!currentUser.IsAuthenticated())
        {
            return null;
        }

        Guid userId = currentUser.GetUserId();
        return userId == Guid.Empty ? null : userId.ToString();
    }

    private async Task<(string? PersonRefId, string? Name)> ResolveInitiatorMetadataAsync(
        string? suppliedInitiatorPersonRefId,
        string initiatorUserId,
        string anchorPersonRefId,
        string anchorName,
        CancellationToken cancellationToken)
    {
        if (!string.IsNullOrWhiteSpace(suppliedInitiatorPersonRefId))
        {
            string trimmed = suppliedInitiatorPersonRefId.Trim();
            if (string.Equals(trimmed, anchorPersonRefId, StringComparison.OrdinalIgnoreCase))
            {
                return (trimmed, anchorName);
            }

            PersonDirectoryDto? person = await peopleDirectoryService
                .GetPersonByRefIdAsync(trimmed, cancellationToken: cancellationToken)
                .ConfigureAwait(false);

            return (trimmed, person?.FullName ?? currentUser.Name ?? trimmed);
        }

        PersonDirectoryDto? initiatorPerson = await peopleDirectoryService
            .GetPersonByUserIdAsync(initiatorUserId, cancellationToken: cancellationToken)
            .ConfigureAwait(false);

        return (
            initiatorPerson?.PersonRefId,
            !string.IsNullOrWhiteSpace(initiatorPerson?.FullName)
                ? initiatorPerson.FullName
                : currentUser.Name ?? initiatorUserId);
    }

    private async Task MarkDispatchedDocumentFaultedAsync(
        Guid documentId,
        string failureMessage,
        CancellationToken cancellationToken)
    {
        ApprovalDocument? tracked = await dbContext.ApprovalDocuments
            .Include(x => x.Stages)
            .Include(x => x.Reviews)
            .FirstOrDefaultAsync(x => x.Id == documentId, cancellationToken)
            .ConfigureAwait(false);

        if (tracked is null || tracked.IsTerminal)
        {
            return;
        }

        tracked.MarkFaulted(failureMessage, DateTimeOffset.UtcNow);
        await dbContext.SaveChangesAsync(cancellationToken).ConfigureAwait(false);
    }

    private static bool IsUniqueConstraintViolation(DbUpdateException ex) =>
        ex.InnerException is PostgresException pgEx &&
        string.Equals(pgEx.SqlState, PostgresErrorCodes.UniqueViolation, StringComparison.Ordinal);

    private sealed record ValidatedSubmitInput(
        string WorkflowDefinitionId,
        string Source,
        string DocumentType,
        string DocumentNo,
        string? SourceDocumentRefId,
        string? SourceUrl,
        string Title,
        string AnchorPersonRefId,
        string? SuppliedAnchorUserId,
        string? SuppliedInitiatorUserId,
        string? SuppliedInitiatorPersonRefId,
        JsonDocument Payload);

    private sealed record ResolvedSubmitActors(
        string? AnchorUserId,
        string AnchorName,
        string? InitiatorPersonRefId,
        string InitiatorUserId,
        string? InitiatorName,
        bool IsOnBehalf);

    [LoggerMessage(Level = LogLevel.Debug, Message = "DocumentType '{DocumentType}' for {Source}/{DocumentNo} is not registered in IDocumentTypeRegistry.")]
    private partial void LogUnregisteredDocumentType(string documentType, string source, string documentNo);

    [LoggerMessage(Level = LogLevel.Warning, Message = "Concurrent duplicate active approval submission detected for {Source}/{DocumentType}/{DocumentNo}.")]
    private partial void LogDuplicateActiveSubmission(string source, string documentType, string documentNo, Exception ex);

    [LoggerMessage(Level = LogLevel.Information, Message = "Submitted approval {DocumentRefId} for {Source}/{DocumentType}/{DocumentNo} (Attempt #{AttemptNo}, WorkflowInstanceId={WorkflowInstanceId}).")]
    private partial void LogApprovalSubmitted(string documentRefId, string source, string documentType, string documentNo, int attemptNo, string workflowInstanceId);

    [LoggerMessage(Level = LogLevel.Warning, Message = "Best-effort workflow cancellation failed for WorkflowInstanceId={WorkflowInstanceId} (DocumentRefId={DocumentRefId}).")]
    private partial void LogCancelWorkflowWarning(string workflowInstanceId, string documentRefId, Exception ex);
}

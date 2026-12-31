using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Npgsql;
using Villsource.BuzMag.Approval.Contracts.Constants;
using Villsource.BuzMag.Approval.Contracts.Services;
using Villsource.BuzMag.Approval.Domain.Documents;
using Villsource.BuzMag.Approval.Domain.Identifiers;
using Villsource.BuzMag.Approval.Domain.Specs;
using Villsource.BuzMag.Approval.Domain.ValueObjects;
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

        ApprovalSourceIdentity sourceIdentity = ApprovalSourceIdentity.Create(
            source: request.SourceRef!.Source,
            documentType: request.SourceRef.DocumentType,
            documentNo: request.SourceRef.DocumentNo,
            sourceDocumentRefId: request.SourceRef.SourceDocumentRefId,
            sourceUrl: request.SourceRef.SourceUrl);

        string title = !string.IsNullOrWhiteSpace(request.Title)
            ? request.Title.Trim()
            : $"{sourceIdentity.DocumentType} {sourceIdentity.DocumentNo}";

        var validated = new ValidatedSubmitInput(
            WorkflowDefinitionId: request.WorkflowDefinitionId.Trim(),
            Source: sourceIdentity,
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
        if (documentTypeRegistry is not null && !documentTypeRegistry.Exists(input.Source.DocumentType))
        {
            LogUnregisteredDocumentType(input.Source.DocumentType, input.Source.Source, input.Source.DocumentNo);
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
        ApprovalAnchor anchor = ApprovalAnchor.Create(input.AnchorPersonRefId, anchorUserId, anchorName);

        string? initiatorUserId = input.SuppliedInitiatorUserId ?? ResolveCurrentUserId() ?? anchor.UserId;
        if (string.IsNullOrWhiteSpace(initiatorUserId))
        {
            return (null, SubmitApprovalResult.Failure("INITIATOR_REQUIRED", "InitiatorUserId could not be resolved."));
        }

        (string? initiatorPersonRefId, string? initiatorName) = await ResolveInitiatorMetadataAsync(
            input.SuppliedInitiatorPersonRefId,
            initiatorUserId,
            anchor.PersonRefId,
            anchorName,
            cancellationToken).ConfigureAwait(false);

        ApprovalActor initiator = ApprovalActor.RequiredUser(initiatorUserId, initiatorPersonRefId, initiatorName);

        return (new ResolvedSubmitActors(anchor, initiator), null);
    }

    private static string FallbackIfBlank(string? value, string fallback) =>
        string.IsNullOrWhiteSpace(value) ? fallback : value;

    private IQueryable<ApprovalDocument> QueryBySource(string source, string documentType, string documentNo) =>
        dbContext.ApprovalDocuments
            .Where(x => x.Source == source && x.DocumentType == documentType && x.DocumentNo == documentNo);

    private async Task<(int AttemptNo, SubmitApprovalResult? Error)> TryReserveNextAttemptAsync(
        ValidatedSubmitInput input,
        CancellationToken cancellationToken)
    {
        IQueryable<ApprovalDocument> sourceQuery = QueryBySource(
            input.Source.Source,
            input.Source.DocumentType,
            input.Source.DocumentNo);

        bool hasActiveDuplicate = await sourceQuery
            .AsNoTracking()
            .AnyAsync(
                x => x.Status == ApprovalDocumentStatus.Submitted || x.Status == ApprovalDocumentStatus.InReview,
                cancellationToken)
            .ConfigureAwait(false);

        if (hasActiveDuplicate)
        {
            return (0, SubmitApprovalResult.Failure(
                "ACTIVE_APPROVAL_EXISTS",
                $"An active approval already exists for {input.Source.Source}/{input.Source.DocumentType}/{input.Source.DocumentNo}."));
        }

        int? maxAttempt = await sourceQuery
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
        string correlationId = input.Source.BuildCorrelationId(attemptNo);

        SubmitApprovalDocumentSpec spec = SubmitApprovalDocumentSpec.Create(
            source: input.Source,
            attemptNo: attemptNo,
            title: input.Title,
            anchor: actors.Anchor,
            initiator: actors.Initiator,
            payload: input.Payload,
            workflow: ApprovalWorkflowRef.Create(input.WorkflowDefinitionId, instanceId),
            submittedAtUtc: DateTimeOffset.UtcNow);

        ApprovalDocument document = ApprovalDocument.Submit(spec);

        // CRITICAL ORDERING: persist ApprovalDocument with PreferredInstanceId BEFORE calling
        // DispatchLatestPublishedAsync so synchronous start activities can query it immediately.
        SubmitApprovalResult? saveError = await TrySaveSubmittedDocumentAsync(document, input.Source, cancellationToken)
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
        LogApprovalSubmitted(
            document.ReferenceId.Value,
            input.Source.Source,
            input.Source.DocumentType,
            input.Source.DocumentNo,
            attemptNo,
            resolvedInstanceId);

        return SubmitApprovalResult.Success(
            documentRefId: document.ReferenceId.Value,
            attemptNo: attemptNo,
            workflowInstanceId: resolvedInstanceId,
            correlationId: correlationId);
    }

    private async Task<SubmitApprovalResult?> TrySaveSubmittedDocumentAsync(
        ApprovalDocument document,
        ApprovalSourceIdentity source,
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
            LogDuplicateActiveSubmission(source.Source, source.DocumentType, source.DocumentNo, ex);
            return SubmitApprovalResult.Failure(
                "ACTIVE_APPROVAL_EXISTS",
                $"An active approval already exists for {source.Source}/{source.DocumentType}/{source.DocumentNo}.");
        }
    }

    private static Dictionary<string, object?> BuildWorkflowInput(ApprovalDocument document, JsonDocument payload) =>
        new(StringComparer.OrdinalIgnoreCase)
        {
            [ApprovalWorkflowInputKeys.DocumentRefId] = document.ReferenceId.Value,
            [ApprovalWorkflowInputKeys.Source] = document.Source,
            [ApprovalWorkflowInputKeys.DocumentType] = document.DocumentType,
            [ApprovalWorkflowInputKeys.DocumentNo] = document.DocumentNo,
            [ApprovalWorkflowInputKeys.AnchorPersonRefId] = document.AnchorPersonRefId,
            [ApprovalWorkflowInputKeys.InitiatorPersonRefId] = document.InitiatorPersonRefId,
            [ApprovalWorkflowInputKeys.IsOnBehalf] = document.IsOnBehalf,
            [ApprovalWorkflowInputKeys.Payload] = ApprovalPayloadHelper.ToElsaCompatibleObject(payload.RootElement),
        };

    private async Task<ApprovalActor> ResolveCancelActorAsync(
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

        return ApprovalActor.Optional(resolvedActorUserId, actorPersonRefId, actorName);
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
        ApprovalDocumentId documentId,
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
        ApprovalSourceIdentity Source,
        string Title,
        string AnchorPersonRefId,
        string? SuppliedAnchorUserId,
        string? SuppliedInitiatorUserId,
        string? SuppliedInitiatorPersonRefId,
        JsonDocument Payload);

    private sealed record ResolvedSubmitActors(
        ApprovalAnchor Anchor,
        ApprovalActor Initiator);

    [LoggerMessage(Level = LogLevel.Debug, Message = "DocumentType '{DocumentType}' for {Source}/{DocumentNo} is not registered in IDocumentTypeRegistry.")]
    private partial void LogUnregisteredDocumentType(string documentType, string source, string documentNo);

    [LoggerMessage(Level = LogLevel.Warning, Message = "Concurrent duplicate active approval submission detected for {Source}/{DocumentType}/{DocumentNo}.")]
    private partial void LogDuplicateActiveSubmission(string source, string documentType, string documentNo, Exception ex);

    [LoggerMessage(Level = LogLevel.Information, Message = "Submitted approval {DocumentRefId} for {Source}/{DocumentType}/{DocumentNo} (Attempt #{AttemptNo}, WorkflowInstanceId={WorkflowInstanceId}).")]
    private partial void LogApprovalSubmitted(string documentRefId, string source, string documentType, string documentNo, int attemptNo, string workflowInstanceId);

    [LoggerMessage(Level = LogLevel.Warning, Message = "Best-effort workflow cancellation failed for WorkflowInstanceId={WorkflowInstanceId} (DocumentRefId={DocumentRefId}).")]
    private partial void LogCancelWorkflowWarning(string workflowInstanceId, string documentRefId, Exception ex);
}

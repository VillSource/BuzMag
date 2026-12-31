using System.Diagnostics.CodeAnalysis;
using FSH.Framework.Core.Context;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Npgsql;
using Villsource.BuzMag.Approval.Contracts.Constants;
using Villsource.BuzMag.Approval.Contracts.Dtos;
using Villsource.BuzMag.Approval.Contracts.Services;
using Villsource.BuzMag.Approval.Data;
using Villsource.BuzMag.Approval.Domain.Documents;
using Villsource.BuzMag.Approval.Services.Internal;
using Villsource.BuzMag.Elsa.Contracts.Services;
using Villsource.BuzMag.MasterData.Contracts.Documents;
using Villsource.BuzMag.People.Contracts.Services;
using Villsource.BuzMag.People.Contracts.Services.Dtos;
using Villsource.Tool.UniqueKey;

namespace Villsource.BuzMag.Approval.Services;

public sealed partial class ApprovalService(
    ApprovalDbContext dbContext,
    IWorkflowDispatchGateway workflowDispatchGateway,
    IPeopleDirectoryService peopleDirectoryService,
    ICurrentUser currentUser,
    ILogger<ApprovalService> logger,
    IDocumentTypeRegistry? documentTypeRegistry = null) : IApprovalService
{
    [SuppressMessage("Globalization", "CA1308:Normalize strings to uppercase", Justification = "Correlation ID convention uses lowercase source and documentType segments.")]
    public async Task<SubmitApprovalResult> SubmitAsync(
        SubmitApprovalRequest request,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(request);

        if (string.IsNullOrWhiteSpace(request.WorkflowDefinitionId))
        {
            return SubmitApprovalResult.Failure("INVALID_REQUEST", "WorkflowDefinitionId is required.");
        }

        if (request.SourceRef is null ||
            string.IsNullOrWhiteSpace(request.SourceRef.Source) ||
            string.IsNullOrWhiteSpace(request.SourceRef.DocumentType) ||
            string.IsNullOrWhiteSpace(request.SourceRef.DocumentNo))
        {
            return SubmitApprovalResult.Failure("INVALID_REQUEST", "SourceRef (Source, DocumentType, DocumentNo) is required.");
        }

        if (request.Actors is null || string.IsNullOrWhiteSpace(request.Actors.AnchorPersonRefId))
        {
            return SubmitApprovalResult.Failure("INVALID_REQUEST", "AnchorPersonRefId is required.");
        }

        if (request.Payload is null)
        {
            return SubmitApprovalResult.Failure("INVALID_REQUEST", "Payload is required.");
        }

        string workflowDefinitionId = request.WorkflowDefinitionId.Trim();
        string source = request.SourceRef.Source.Trim();
        string documentType = request.SourceRef.DocumentType.Trim();
        string documentNo = request.SourceRef.DocumentNo.Trim();
        string anchorPersonRefId = request.Actors.AnchorPersonRefId.Trim();

        if (documentTypeRegistry is not null && !documentTypeRegistry.Exists(documentType))
        {
            LogUnregisteredDocumentType(documentType, source, documentNo);
        }

        PersonDirectoryDto? anchorPerson = await peopleDirectoryService
            .GetPersonByRefIdAsync(anchorPersonRefId, cancellationToken: cancellationToken)
            .ConfigureAwait(false);

        string? anchorUserId = !string.IsNullOrWhiteSpace(request.Actors.AnchorUserId)
            ? request.Actors.AnchorUserId.Trim()
            : anchorPerson?.UserId;
        string anchorName = !string.IsNullOrWhiteSpace(anchorPerson?.FullName)
            ? anchorPerson.FullName
            : anchorPersonRefId;

        string? initiatorUserId = !string.IsNullOrWhiteSpace(request.Actors.InitiatorUserId)
            ? request.Actors.InitiatorUserId.Trim()
            : ResolveCurrentUserId();
        initiatorUserId ??= anchorUserId;

        if (string.IsNullOrWhiteSpace(initiatorUserId))
        {
            return SubmitApprovalResult.Failure("INITIATOR_REQUIRED", "InitiatorUserId could not be resolved.");
        }

        (string? initiatorPersonRefId, string? initiatorName) = await ResolveInitiatorMetadataAsync(
            request.Actors.InitiatorPersonRefId,
            initiatorUserId,
            anchorPersonRefId,
            anchorName,
            cancellationToken).ConfigureAwait(false);

        bool isOnBehalf = initiatorPersonRefId is not null
            ? !string.Equals(initiatorPersonRefId, anchorPersonRefId, StringComparison.OrdinalIgnoreCase)
            : anchorUserId is not null && !string.Equals(initiatorUserId, anchorUserId, StringComparison.OrdinalIgnoreCase);

        bool hasActiveDuplicate = await dbContext.ApprovalDocuments
            .AsNoTracking()
            .AnyAsync(
                x => x.Source == source &&
                     x.DocumentType == documentType &&
                     x.DocumentNo == documentNo &&
                     (x.Status == ApprovalDocumentStatus.Submitted || x.Status == ApprovalDocumentStatus.InReview),
                cancellationToken)
            .ConfigureAwait(false);

        if (hasActiveDuplicate)
        {
            return SubmitApprovalResult.Failure(
                "ACTIVE_APPROVAL_EXISTS",
                $"An active approval already exists for {source}/{documentType}/{documentNo}.");
        }

        int? maxAttempt = await dbContext.ApprovalDocuments
            .AsNoTracking()
            .Where(x => x.Source == source && x.DocumentType == documentType && x.DocumentNo == documentNo)
            .MaxAsync(x => (int?)x.AttemptNo, cancellationToken)
            .ConfigureAwait(false);

        int attemptNo = (maxAttempt ?? 0) + 1;
        string instanceId = VillsourceId.Key;
        string correlationId = $"{source.ToLowerInvariant()}:{documentType.ToLowerInvariant()}:{documentNo}:{attemptNo}";
        string title = !string.IsNullOrWhiteSpace(request.Title)
            ? request.Title.Trim()
            : $"{documentType} {documentNo}";

        DateTimeOffset nowUtc = DateTimeOffset.UtcNow;

        ApprovalDocument document = ApprovalDocument.Submit(
            source: source,
            documentType: documentType,
            documentNo: documentNo,
            sourceDocumentRefId: request.SourceRef.SourceDocumentRefId,
            sourceUrl: request.SourceRef.SourceUrl,
            attemptNo: attemptNo,
            title: title,
            anchorPersonRefId: anchorPersonRefId,
            anchorUserId: anchorUserId,
            anchorName: anchorName,
            initiatorPersonRefId: initiatorPersonRefId,
            initiatorUserId: initiatorUserId,
            initiatorName: initiatorName,
            isOnBehalf: isOnBehalf,
            payload: request.Payload,
            workflowDefinitionId: workflowDefinitionId,
            workflowInstanceId: instanceId,
            submittedAtUtc: nowUtc);

        dbContext.ApprovalDocuments.Add(document);

        // CRITICAL ORDERING: persist ApprovalDocument with PreferredInstanceId BEFORE calling
        // DispatchLatestPublishedAsync so synchronous start activities can query it immediately.
        try
        {
            await dbContext.SaveChangesAsync(cancellationToken).ConfigureAwait(false);
        }
        catch (DbUpdateException ex) when (IsUniqueConstraintViolation(ex))
        {
            dbContext.Entry(document).State = EntityState.Detached;
            LogDuplicateActiveSubmission(source, documentType, documentNo, ex);
            return SubmitApprovalResult.Failure(
                "ACTIVE_APPROVAL_EXISTS",
                $"An active approval already exists for {source}/{documentType}/{documentNo}.");
        }

        var workflowInput = new Dictionary<string, object?>(StringComparer.OrdinalIgnoreCase)
        {
            [ApprovalWorkflowInputKeys.DocumentRefId] = document.ReferenceId,
            [ApprovalWorkflowInputKeys.Source] = document.Source,
            [ApprovalWorkflowInputKeys.DocumentType] = document.DocumentType,
            [ApprovalWorkflowInputKeys.DocumentNo] = document.DocumentNo,
            [ApprovalWorkflowInputKeys.AnchorPersonRefId] = document.AnchorPersonRefId,
            [ApprovalWorkflowInputKeys.InitiatorPersonRefId] = document.InitiatorPersonRefId,
            [ApprovalWorkflowInputKeys.IsOnBehalf] = document.IsOnBehalf,
            [ApprovalWorkflowInputKeys.Payload] = ApprovalPayloadHelper.ToElsaCompatibleObject(request.Payload.RootElement),
        };

        DispatchWorkflowResult dispatchResult = await workflowDispatchGateway
            .DispatchLatestPublishedAsync(
                new DispatchWorkflowRequest(
                    WorkflowDefinitionId: workflowDefinitionId,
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

        LogApprovalSubmitted(document.ReferenceId, source, documentType, documentNo, attemptNo, dispatchResult.WorkflowInstanceId ?? instanceId);

        return SubmitApprovalResult.Success(
            documentRefId: document.ReferenceId,
            attemptNo: attemptNo,
            workflowInstanceId: dispatchResult.WorkflowInstanceId ?? instanceId,
            correlationId: correlationId);
    }

    public async Task<bool> CancelBySourceAsync(
        string source,
        string documentType,
        string documentNo,
        string? actorUserId = null,
        string? reason = null,
        CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(source);
        ArgumentException.ThrowIfNullOrWhiteSpace(documentType);
        ArgumentException.ThrowIfNullOrWhiteSpace(documentNo);

        string normalizedSource = source.Trim();
        string normalizedDocType = documentType.Trim();
        string normalizedDocNo = documentNo.Trim();

        ApprovalDocument? document = await dbContext.ApprovalDocuments
            .Include(x => x.Stages)
            .Include(x => x.Reviews)
            .FirstOrDefaultAsync(
                x => x.Source == normalizedSource &&
                     x.DocumentType == normalizedDocType &&
                     x.DocumentNo == normalizedDocNo &&
                     (x.Status == ApprovalDocumentStatus.Submitted || x.Status == ApprovalDocumentStatus.InReview),
                cancellationToken)
            .ConfigureAwait(false);

        if (document is null || document.IsTerminal)
        {
            return false;
        }

        string? resolvedActorUserId = !string.IsNullOrWhiteSpace(actorUserId)
            ? actorUserId.Trim()
            : ResolveCurrentUserId();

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

        document.Cancel(resolvedActorUserId, actorPersonRefId, actorName, reason, DateTimeOffset.UtcNow);
        await dbContext.SaveChangesAsync(cancellationToken).ConfigureAwait(false);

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

    public async Task<ApprovalDocumentDetailDto?> GetBySourceAsync(
        string source,
        string documentType,
        string documentNo,
        CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(source);
        ArgumentException.ThrowIfNullOrWhiteSpace(documentType);
        ArgumentException.ThrowIfNullOrWhiteSpace(documentNo);

        string normalizedSource = source.Trim();
        string normalizedDocType = documentType.Trim();
        string normalizedDocNo = documentNo.Trim();

        List<ApprovalAttemptBriefDto> attempts = await dbContext.ApprovalDocuments
            .AsNoTracking()
            .Where(x => x.Source == normalizedSource &&
                        x.DocumentType == normalizedDocType &&
                        x.DocumentNo == normalizedDocNo)
            .OrderByDescending(x => x.AttemptNo)
            .Select(x => new ApprovalAttemptBriefDto(
                x.ReferenceId,
                x.AttemptNo,
                x.Status,
                x.FinalOutcome,
                x.SubmittedAtUtc,
                x.CompletedAtUtc))
            .ToListAsync(cancellationToken)
            .ConfigureAwait(false);

        if (attempts.Count == 0)
        {
            return null;
        }

        string latestRefId = attempts[0].DocumentRefId;

        ApprovalDocument? latestDocument = await dbContext.ApprovalDocuments
            .AsNoTracking()
            .Include(x => x.Stages)
            .Include(x => x.Reviews)
            .FirstOrDefaultAsync(x => x.ReferenceId == latestRefId, cancellationToken)
            .ConfigureAwait(false);

        return latestDocument is null
            ? null
            : ApprovalDocumentMapper.ToDetailDto(latestDocument, attempts);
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

    [LoggerMessage(Level = LogLevel.Debug, Message = "DocumentType '{DocumentType}' for {Source}/{DocumentNo} is not registered in IDocumentTypeRegistry.")]
    private partial void LogUnregisteredDocumentType(string documentType, string source, string documentNo);

    [LoggerMessage(Level = LogLevel.Warning, Message = "Concurrent duplicate active approval submission detected for {Source}/{DocumentType}/{DocumentNo}.")]
    private partial void LogDuplicateActiveSubmission(string source, string documentType, string documentNo, Exception ex);

    [LoggerMessage(Level = LogLevel.Information, Message = "Submitted approval {DocumentRefId} for {Source}/{DocumentType}/{DocumentNo} (Attempt #{AttemptNo}, WorkflowInstanceId={WorkflowInstanceId}).")]
    private partial void LogApprovalSubmitted(string documentRefId, string source, string documentType, string documentNo, int attemptNo, string workflowInstanceId);

    [LoggerMessage(Level = LogLevel.Warning, Message = "Best-effort workflow cancellation failed for WorkflowInstanceId={WorkflowInstanceId} (DocumentRefId={DocumentRefId}).")]
    private partial void LogCancelWorkflowWarning(string workflowInstanceId, string documentRefId, Exception ex);
}

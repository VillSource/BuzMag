using FSH.Framework.Core.Context;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Villsource.BuzMag.Approval.Contracts.Constants;
using Villsource.BuzMag.Approval.Contracts.Dtos;
using Villsource.BuzMag.Approval.Contracts.Services;
using Villsource.BuzMag.Approval.Data;
using Villsource.BuzMag.Approval.Domain.Documents;
using Villsource.BuzMag.Approval.Domain.Identifiers;
using Villsource.BuzMag.Approval.Domain.ValueObjects;
using Villsource.BuzMag.Approval.Services.Internal;
using Villsource.BuzMag.Elsa.Contracts.Services;
using Villsource.BuzMag.MasterData.Contracts.Documents;
using Villsource.BuzMag.People.Contracts.Services;

namespace Villsource.BuzMag.Approval.Services;

public sealed partial class ApprovalService(
    ApprovalDbContext dbContext,
    IWorkflowDispatchGateway workflowDispatchGateway,
    IPeopleDirectoryService peopleDirectoryService,
    ICurrentUser currentUser,
    ILogger<ApprovalService> logger,
    IDocumentTypeRegistry? documentTypeRegistry = null) : IApprovalService
{
    public async Task<SubmitApprovalResult> SubmitAsync(
        SubmitApprovalRequest request,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(request);

        (ValidatedSubmitInput? input, SubmitApprovalResult? validationError) = ValidateSubmitRequest(request);
        if (validationError is not null || input is null)
        {
            return validationError!;
        }

        WarnIfUnregisteredDocumentType(input);

        (ResolvedSubmitActors? actors, SubmitApprovalResult? actorError) =
            await ResolveSubmitActorsAsync(input, cancellationToken).ConfigureAwait(false);
        if (actorError is not null || actors is null)
        {
            return actorError!;
        }

        (int attemptNo, SubmitApprovalResult? attemptError) =
            await TryReserveNextAttemptAsync(input, cancellationToken).ConfigureAwait(false);
        if (attemptError is not null)
        {
            return attemptError;
        }

        return await PersistAndDispatchAsync(input, actors, attemptNo, cancellationToken).ConfigureAwait(false);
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

        ApprovalDocument? document = await QueryBySource(source.Trim(), documentType.Trim(), documentNo.Trim())
            .Include(x => x.Stages)
            .Include(x => x.Reviews)
            .FirstOrDefaultAsync(
                x => x.Status == ApprovalDocumentStatus.Submitted || x.Status == ApprovalDocumentStatus.InReview,
                cancellationToken)
            .ConfigureAwait(false);

        if (document is null || document.IsTerminal)
        {
            return false;
        }

        ApprovalActor cancelActor = await ResolveCancelActorAsync(actorUserId, cancellationToken)
            .ConfigureAwait(false);

        document.Cancel(cancelActor, reason, DateTimeOffset.UtcNow);
        await dbContext.SaveChangesAsync(cancellationToken).ConfigureAwait(false);

        await TryCancelWorkflowInstanceAsync(document.WorkflowInstanceId, document.ReferenceId.Value, cancellationToken)
            .ConfigureAwait(false);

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

        List<AttemptRow> attemptRows = await QueryBySource(source.Trim(), documentType.Trim(), documentNo.Trim())
            .AsNoTracking()
            .OrderByDescending(x => x.AttemptNo)
            .Select(x => new AttemptRow(
                x.ReferenceId,
                x.AttemptNo,
                x.Status,
                x.FinalOutcome,
                x.SubmittedAtUtc,
                x.CompletedAtUtc))
            .ToListAsync(cancellationToken)
            .ConfigureAwait(false);

        if (attemptRows.Count == 0)
        {
            return null;
        }

        ApprovalDocumentRefId latestRefId = attemptRows[0].ReferenceId;
        List<ApprovalAttemptBriefDto> attempts = attemptRows
            .Select(x => new ApprovalAttemptBriefDto(
                x.ReferenceId.Value,
                x.AttemptNo,
                x.Status,
                x.FinalOutcome,
                x.SubmittedAtUtc,
                x.CompletedAtUtc))
            .ToList();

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

    private sealed record AttemptRow(
        ApprovalDocumentRefId ReferenceId,
        int AttemptNo,
        ApprovalDocumentStatus Status,
        string? FinalOutcome,
        DateTimeOffset SubmittedAtUtc,
        DateTimeOffset? CompletedAtUtc);
}

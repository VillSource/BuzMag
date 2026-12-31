using FSH.Framework.Core.Context;
using FSH.Framework.Core.Exceptions;
using Mediator;
using Microsoft.EntityFrameworkCore;
using Villsource.BuzMag.Approval.Contracts.Constants;
using Villsource.BuzMag.Approval.Contracts.Dtos;
using Villsource.BuzMag.Approval.Contracts.v1;
using Villsource.BuzMag.Approval.Data;
using Villsource.BuzMag.Approval.Domain.Documents;
using Villsource.BuzMag.Approval.Domain.Identifiers;
using Villsource.BuzMag.Approval.Services;
using Villsource.BuzMag.Approval.Services.Internal;
using Villsource.BuzMag.People.Contracts.Services;

namespace Villsource.BuzMag.Approval.Features.v1.Queries.GetApprovalDocumentDetail;

public sealed class GetApprovalDocumentDetailQueryHandler(
    ApprovalDbContext dbContext,
    ICurrentUser currentUser,
    IPeopleDirectoryService peopleDirectoryService,
    IApprovalDecisionService approvalDecisionService)
    : IQueryHandler<GetApprovalDocumentDetailQuery, ApprovalDocumentDetailDto>
{
    public async ValueTask<ApprovalDocumentDetailDto> Handle(
        GetApprovalDocumentDetailQuery query,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(query);

        ApprovalQueryAuthorizationHelper.RequireCurrentUserId(currentUser);
        string normalizedRefId = query.DocumentRefId.Trim();
        if (!ApprovalDocumentRefId.TryFrom(normalizedRefId, out ApprovalDocumentRefId docRefId))
        {
            throw new NotFoundException($"Approval document '{normalizedRefId}' was not found.");
        }

        ApprovalDocument? document = await dbContext.ApprovalDocuments
            .AsNoTracking()
            .Include(x => x.Stages)
            .Include(x => x.Reviews)
            .FirstOrDefaultAsync(x => x.ReferenceId == docRefId, cancellationToken)
            .ConfigureAwait(false);

        if (document is null)
        {
            throw new NotFoundException($"Approval document '{normalizedRefId}' was not found.");
        }

        await ApprovalQueryAuthorizationHelper.EnsureCanViewAsync(
            document,
            currentUser,
            peopleDirectoryService,
            approvalDecisionService,
            cancellationToken).ConfigureAwait(false);

        List<AttemptRow> attemptRows = await dbContext.ApprovalDocuments
            .AsNoTracking()
            .Where(x => x.Source == document.Source &&
                        x.DocumentType == document.DocumentType &&
                        x.DocumentNo == document.DocumentNo)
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

        List<ApprovalAttemptBriefDto> attempts = attemptRows
            .Select(x => new ApprovalAttemptBriefDto(
                x.ReferenceId.Value,
                x.AttemptNo,
                x.Status,
                x.FinalOutcome,
                x.SubmittedAtUtc,
                x.CompletedAtUtc))
            .ToList();

        return ApprovalDocumentMapper.ToDetailDto(document, attempts);
    }

    private sealed record AttemptRow(
        ApprovalDocumentRefId ReferenceId,
        int AttemptNo,
        ApprovalDocumentStatus Status,
        string? FinalOutcome,
        DateTimeOffset SubmittedAtUtc,
        DateTimeOffset? CompletedAtUtc);
}

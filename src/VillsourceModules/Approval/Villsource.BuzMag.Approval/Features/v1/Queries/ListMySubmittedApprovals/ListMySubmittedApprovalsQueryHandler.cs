using FSH.Framework.Core.Context;
using FSH.Framework.Shared.Persistence;
using Mediator;
using Microsoft.EntityFrameworkCore;
using Villsource.BuzMag.Approval.Contracts.Constants;
using Villsource.BuzMag.Approval.Contracts.Dtos;
using Villsource.BuzMag.Approval.Contracts.v1;
using Villsource.BuzMag.Approval.Data;
using Villsource.BuzMag.Approval.Domain.Documents;

namespace Villsource.BuzMag.Approval.Features.v1.Queries.ListMySubmittedApprovals;

public sealed class ListMySubmittedApprovalsQueryHandler(
    ApprovalDbContext dbContext,
    ICurrentUser currentUser)
    : IQueryHandler<ListMySubmittedApprovalsQuery, PagedResponse<ApprovalDocumentSummaryDto>>
{
    public async ValueTask<PagedResponse<ApprovalDocumentSummaryDto>> Handle(
        ListMySubmittedApprovalsQuery query,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(query);

        string userId = ApprovalQueryAuthorizationHelper.RequireCurrentUserId(currentUser);

        IQueryable<ApprovalDocument> q = dbContext.ApprovalDocuments
            .AsNoTracking()
            .Where(d => d.InitiatorUserId == userId);

        q = query.Scope switch
        {
            ApprovalSubmissionScope.Self => q.Where(d => !d.IsOnBehalf),
            ApprovalSubmissionScope.OnBehalfOfOthers => q.Where(d => d.IsOnBehalf),
            _ => q,
        };

        if (!string.IsNullOrWhiteSpace(query.Source))
        {
            string source = query.Source.Trim();
            q = q.Where(d => d.Source == source);
        }

        if (!string.IsNullOrWhiteSpace(query.DocumentType))
        {
            string documentType = query.DocumentType.Trim();
            q = q.Where(d => d.DocumentType == documentType);
        }

        if (query.Status.HasValue)
        {
            ApprovalDocumentStatus status = query.Status.Value;
            q = q.Where(d => d.Status == status);
        }

        if (!string.IsNullOrWhiteSpace(query.Keyword))
        {
            string pattern = ApprovalPagedResponseHelper.BuildILikePattern(query.Keyword);
            q = q.Where(d =>
                EF.Functions.ILike(d.DocumentNo, pattern, "\\") ||
                EF.Functions.ILike(d.Title, pattern, "\\") ||
                (d.AnchorName != null && EF.Functions.ILike(d.AnchorName, pattern, "\\")));
        }

        IQueryable<DocumentSummaryRow> projected = q
            .OrderByDescending(d => d.SubmittedAtUtc)
            .ThenByDescending(d => d.Id)
            .Select(d => new DocumentSummaryRow(
                d.Id,
                d.ReferenceId,
                d.Source,
                d.DocumentType,
                d.DocumentNo,
                d.SourceDocumentRefId,
                d.SourceUrl,
                d.AttemptNo,
                d.Title,
                d.AnchorPersonRefId,
                d.AnchorUserId,
                d.AnchorName,
                d.InitiatorPersonRefId,
                d.InitiatorUserId,
                d.InitiatorName,
                d.IsOnBehalf,
                d.Status,
                d.BusinessStatus,
                d.CurrentStageName,
                d.FinalOutcome,
                d.SubmittedAtUtc,
                d.CompletedAtUtc));

        PagedResponse<DocumentSummaryRow> page = await ApprovalPagedResponseHelper
            .CreateAsync(projected, query.PageNumber, query.PageSize, cancellationToken)
            .ConfigureAwait(false);

        Dictionary<Guid, List<string>> pendingReviewersByDoc = await LoadPendingReviewerNamesAsync(
            dbContext,
            page.Items.Select(x => x.Id).ToList(),
            cancellationToken).ConfigureAwait(false);

        List<ApprovalDocumentSummaryDto> items = page.Items
            .Select(d => new ApprovalDocumentSummaryDto(
                DocumentRefId: d.ReferenceId,
                Source: d.Source,
                DocumentType: d.DocumentType,
                DocumentNo: d.DocumentNo,
                SourceDocumentRefId: d.SourceDocumentRefId,
                SourceUrl: d.SourceUrl,
                AttemptNo: d.AttemptNo,
                Title: d.Title,
                AnchorPersonRefId: d.AnchorPersonRefId,
                AnchorUserId: d.AnchorUserId,
                AnchorName: d.AnchorName,
                InitiatorPersonRefId: d.InitiatorPersonRefId,
                InitiatorUserId: d.InitiatorUserId,
                InitiatorName: d.InitiatorName,
                IsOnBehalf: d.IsOnBehalf,
                Status: d.Status,
                BusinessStatus: d.BusinessStatus,
                CurrentStageName: d.CurrentStageName,
                PendingReviewerNames: pendingReviewersByDoc.TryGetValue(d.Id, out List<string>? names) ? names : [],
                FinalOutcome: d.FinalOutcome,
                SubmittedAtUtc: d.SubmittedAtUtc,
                CompletedAtUtc: d.CompletedAtUtc))
            .ToList();

        return new PagedResponse<ApprovalDocumentSummaryDto>
        {
            Items = items,
            PageNumber = page.PageNumber,
            PageSize = page.PageSize,
            TotalCount = page.TotalCount,
            TotalPages = page.TotalPages,
        };
    }

    internal static async Task<Dictionary<Guid, List<string>>> LoadPendingReviewerNamesAsync(
        ApprovalDbContext dbContext,
        IReadOnlyCollection<Guid> documentIds,
        CancellationToken cancellationToken)
    {
        if (documentIds.Count == 0)
        {
            return [];
        }

        var rows = await dbContext.ApprovalReviews
            .AsNoTracking()
            .Where(r => documentIds.Contains(r.ApprovalDocumentId) && r.Status == ApprovalReviewStatus.Pending)
            .OrderBy(r => r.AssignedAtUtc)
            .Select(r => new { r.ApprovalDocumentId, r.ReviewerName })
            .ToListAsync(cancellationToken)
            .ConfigureAwait(false);

        return rows
            .GroupBy(r => r.ApprovalDocumentId)
            .ToDictionary(g => g.Key, g => g.Select(x => x.ReviewerName).ToList());
    }

    internal sealed record DocumentSummaryRow(
        Guid Id,
        string ReferenceId,
        string Source,
        string DocumentType,
        string DocumentNo,
        string? SourceDocumentRefId,
        string? SourceUrl,
        int AttemptNo,
        string Title,
        string AnchorPersonRefId,
        string? AnchorUserId,
        string? AnchorName,
        string? InitiatorPersonRefId,
        string InitiatorUserId,
        string? InitiatorName,
        bool IsOnBehalf,
        ApprovalDocumentStatus Status,
        string? BusinessStatus,
        string? CurrentStageName,
        string? FinalOutcome,
        DateTimeOffset SubmittedAtUtc,
        DateTimeOffset? CompletedAtUtc);
}

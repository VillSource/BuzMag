using FSH.Framework.Shared.Persistence;
using Microsoft.EntityFrameworkCore;
using Villsource.BuzMag.Approval.Contracts.Constants;
using Villsource.BuzMag.Approval.Contracts.Dtos;
using Villsource.BuzMag.Approval.Data;
using Villsource.BuzMag.Approval.Domain.Documents;
using Villsource.BuzMag.Approval.Domain.Identifiers;

namespace Villsource.BuzMag.Approval.Features.v1.Queries;

internal static class ApprovalDocumentSummaryQueryHelper
{
    public static IQueryable<ApprovalDocument> ApplyCommonDocumentFilters(
        IQueryable<ApprovalDocument> query,
        string? source,
        string? documentType,
        ApprovalDocumentStatus? status)
    {
        if (!string.IsNullOrWhiteSpace(source))
        {
            string trimmedSource = source.Trim();
            query = query.Where(d => d.Source == trimmedSource);
        }

        if (!string.IsNullOrWhiteSpace(documentType))
        {
            string trimmedDocumentType = documentType.Trim();
            query = query.Where(d => d.DocumentType == trimmedDocumentType);
        }

        if (status.HasValue)
        {
            ApprovalDocumentStatus statusValue = status.Value;
            query = query.Where(d => d.Status == statusValue);
        }

        return query;
    }

    public static IQueryable<DocumentSummaryRow> ProjectToSummaryRows(
        IQueryable<ApprovalDocument> query)
    {
        return query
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
    }

    public static async Task<PagedResponse<ApprovalDocumentSummaryDto>> BuildPagedSummaryResponseAsync(
        ApprovalDbContext dbContext,
        IQueryable<ApprovalDocument> filteredQuery,
        int? pageNumber,
        int? pageSize,
        CancellationToken cancellationToken)
    {
        IQueryable<DocumentSummaryRow> projected = ProjectToSummaryRows(filteredQuery);

        PagedResponse<DocumentSummaryRow> page = await ApprovalPagedResponseHelper
            .CreateAsync(projected, pageNumber, pageSize, cancellationToken)
            .ConfigureAwait(false);

        Dictionary<ApprovalDocumentId, List<string>> pendingReviewersByDoc = await LoadPendingReviewerNamesAsync(
            dbContext,
            page.Items.Select(x => x.Id).ToList(),
            cancellationToken).ConfigureAwait(false);

        List<ApprovalDocumentSummaryDto> items = page.Items
            .Select(row => MapToDto(row, pendingReviewersByDoc))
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

    public static async Task<Dictionary<ApprovalDocumentId, List<string>>> LoadPendingReviewerNamesAsync(
        ApprovalDbContext dbContext,
        IReadOnlyCollection<ApprovalDocumentId> documentIds,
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

    private static ApprovalDocumentSummaryDto MapToDto(
        DocumentSummaryRow row,
        Dictionary<ApprovalDocumentId, List<string>> pendingReviewersByDoc)
    {
        List<string> pendingNames = pendingReviewersByDoc.TryGetValue(row.Id, out List<string>? names)
            ? names
            : [];

        return new ApprovalDocumentSummaryDto(
            DocumentRefId: row.ReferenceId.Value,
            Source: row.Source,
            DocumentType: row.DocumentType,
            DocumentNo: row.DocumentNo,
            SourceDocumentRefId: row.SourceDocumentRefId,
            SourceUrl: row.SourceUrl,
            AttemptNo: row.AttemptNo,
            Title: row.Title,
            AnchorPersonRefId: row.AnchorPersonRefId,
            AnchorUserId: row.AnchorUserId,
            AnchorName: row.AnchorName,
            InitiatorPersonRefId: row.InitiatorPersonRefId,
            InitiatorUserId: row.InitiatorUserId,
            InitiatorName: row.InitiatorName,
            IsOnBehalf: row.IsOnBehalf,
            Status: row.Status,
            BusinessStatus: row.BusinessStatus,
            CurrentStageName: row.CurrentStageName,
            PendingReviewerNames: pendingNames,
            FinalOutcome: row.FinalOutcome,
            SubmittedAtUtc: row.SubmittedAtUtc,
            CompletedAtUtc: row.CompletedAtUtc);
    }

    internal sealed record DocumentSummaryRow(
        ApprovalDocumentId Id,
        ApprovalDocumentRefId ReferenceId,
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

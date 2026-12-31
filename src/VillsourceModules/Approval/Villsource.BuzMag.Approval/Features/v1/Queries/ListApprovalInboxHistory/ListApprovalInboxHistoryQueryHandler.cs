using System.Text.Json;
using FSH.Framework.Core.Context;
using FSH.Framework.Persistence;
using FSH.Framework.Shared.Persistence;
using Mediator;
using Microsoft.EntityFrameworkCore;
using Villsource.BuzMag.Approval.Contracts.Constants;
using Villsource.BuzMag.Approval.Contracts.Dtos;
using Villsource.BuzMag.Approval.Contracts.v1;
using Villsource.BuzMag.Approval.Data;

namespace Villsource.BuzMag.Approval.Features.v1.Queries.ListApprovalInboxHistory;

public sealed class ListApprovalInboxHistoryQueryHandler(
    ApprovalDbContext dbContext,
    ICurrentUser currentUser)
    : IQueryHandler<ListApprovalInboxHistoryQuery, PagedResponse<ApprovalInboxHistoryItemDto>>
{
    public async ValueTask<PagedResponse<ApprovalInboxHistoryItemDto>> Handle(
        ListApprovalInboxHistoryQuery query,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(query);

        string userId = ApprovalQueryAuthorizationHelper.RequireCurrentUserId(currentUser);
        DateTimeOffset nowUtc = DateTimeOffset.UtcNow;

        var joined =
            from review in dbContext.ApprovalReviews.AsNoTracking()
            join doc in dbContext.ApprovalDocuments.AsNoTracking() on review.ApprovalDocumentId equals doc.Id
            join stage in dbContext.ApprovalStages.AsNoTracking() on review.ApprovalStageId equals stage.Id
            where review.ReviewerUserId == userId
                  && !doc.IsDeleted
            select new { review, doc, stage };

        if (!string.IsNullOrWhiteSpace(query.Source))
        {
            string source = query.Source.Trim();
            joined = joined.Where(x => x.doc.Source == source);
        }

        if (!string.IsNullOrWhiteSpace(query.DocumentType))
        {
            string documentType = query.DocumentType.Trim();
            joined = joined.Where(x => x.doc.DocumentType == documentType);
        }

        if (query.Status.HasValue)
        {
            ApprovalDocumentStatus status = query.Status.Value;
            joined = joined.Where(x => x.doc.Status == status);
        }

        if (query.ReviewStatus.HasValue)
        {
            ApprovalReviewStatus reviewStatus = query.ReviewStatus.Value;
            joined = joined.Where(x => x.review.Status == reviewStatus);
        }

        if (query.OverdueOnly == true)
        {
            joined = joined.Where(x =>
                x.review.DueAtUtc != null &&
                ((x.review.ReviewedAtUtc != null && x.review.ReviewedAtUtc > x.review.DueAtUtc) ||
                 (x.review.ReviewedAtUtc == null && x.review.DueAtUtc < nowUtc)));
        }

        if (!string.IsNullOrWhiteSpace(query.Keyword))
        {
            string pattern = ApprovalPagedResponseHelper.BuildILikePattern(query.Keyword);
            joined = joined.Where(x =>
                EF.Functions.ILike(x.doc.DocumentNo, pattern, "\\") ||
                EF.Functions.ILike(x.doc.Title, pattern, "\\") ||
                (x.doc.AnchorName != null && EF.Functions.ILike(x.doc.AnchorName, pattern, "\\")) ||
                (x.doc.InitiatorName != null && EF.Functions.ILike(x.doc.InitiatorName, pattern, "\\")));
        }

        IQueryable<InboxHistoryRow> projected = joined
            .OrderByDescending(x => x.review.ReviewedAtUtc ?? x.review.AssignedAtUtc)
            .ThenByDescending(x => x.review.AssignedAtUtc)
            .Select(x => new InboxHistoryRow(
                x.review.ReferenceId,
                x.doc.ReferenceId,
                x.stage.ReferenceId,
                x.doc.Source,
                x.doc.DocumentType,
                x.doc.DocumentNo,
                x.doc.SourceDocumentRefId,
                x.doc.SourceUrl,
                x.doc.Title,
                x.stage.StageName,
                x.stage.Instructions,
                x.stage.Mode,
                x.doc.AnchorPersonRefId,
                x.doc.AnchorName,
                x.doc.InitiatorPersonRefId,
                x.doc.InitiatorName,
                x.doc.IsOnBehalf,
                x.review.ResolvedByRule,
                x.review.DelegatedFromPersonRefId,
                x.review.DelegatedFromName,
                x.doc.Status,
                x.doc.BusinessStatus,
                x.review.Status,
                x.review.Decision,
                x.review.IsCustomAction,
                x.review.Comment,
                x.doc.Payload,
                x.review.AssignedAtUtc,
                x.review.DueAtUtc,
                x.review.ReviewedAtUtc));

        PagedResponse<InboxHistoryRow> page = await projected
            .ToPagedResponseAsync(query, cancellationToken)
            .ConfigureAwait(false);

        List<ApprovalInboxHistoryItemDto> items = new(page.Items.Count);
        foreach (InboxHistoryRow row in page.Items)
        {
            using JsonDocument payloadDoc = row.Payload;
            bool isOverdue = row.DueAtUtc.HasValue && (row.ReviewedAtUtc.HasValue
                ? row.ReviewedAtUtc.Value > row.DueAtUtc.Value
                : row.DueAtUtc.Value < nowUtc);

            items.Add(new ApprovalInboxHistoryItemDto(
                ReviewRefId: row.ReviewRefId,
                DocumentRefId: row.DocumentRefId,
                StageRefId: row.StageRefId,
                Source: row.Source,
                DocumentType: row.DocumentType,
                DocumentNo: row.DocumentNo,
                SourceDocumentRefId: row.SourceDocumentRefId,
                SourceUrl: row.SourceUrl,
                Title: row.Title,
                StageName: row.StageName,
                Instructions: row.Instructions,
                StageMode: row.StageMode,
                AnchorPersonRefId: row.AnchorPersonRefId,
                AnchorName: row.AnchorName,
                InitiatorPersonRefId: row.InitiatorPersonRefId,
                InitiatorName: row.InitiatorName,
                IsOnBehalf: row.IsOnBehalf,
                ResolvedByRule: row.ResolvedByRule,
                DelegatedFromPersonRefId: row.DelegatedFromPersonRefId,
                DelegatedFromName: row.DelegatedFromName,
                Status: row.Status,
                BusinessStatus: row.BusinessStatus,
                ReviewStatus: row.ReviewStatus,
                Decision: row.Decision,
                IsCustomAction: row.IsCustomAction,
                Comment: row.Comment,
                Payload: payloadDoc.RootElement.Clone(),
                AssignedAtUtc: row.AssignedAtUtc,
                DueAtUtc: row.DueAtUtc,
                ReviewedAtUtc: row.ReviewedAtUtc,
                IsOverdue: isOverdue));
        }

        return new PagedResponse<ApprovalInboxHistoryItemDto>
        {
            Items = items,
            PageNumber = page.PageNumber,
            PageSize = page.PageSize,
            TotalCount = page.TotalCount,
            TotalPages = page.TotalPages,
        };
    }

    private sealed record InboxHistoryRow(
        string ReviewRefId,
        string DocumentRefId,
        string StageRefId,
        string Source,
        string DocumentType,
        string DocumentNo,
        string? SourceDocumentRefId,
        string? SourceUrl,
        string Title,
        string StageName,
        string? Instructions,
        ApprovalStageMode StageMode,
        string AnchorPersonRefId,
        string? AnchorName,
        string? InitiatorPersonRefId,
        string? InitiatorName,
        bool IsOnBehalf,
        string ResolvedByRule,
        string? DelegatedFromPersonRefId,
        string? DelegatedFromName,
        ApprovalDocumentStatus Status,
        string? BusinessStatus,
        ApprovalReviewStatus ReviewStatus,
        string? Decision,
        bool IsCustomAction,
        string? Comment,
        JsonDocument Payload,
        DateTimeOffset AssignedAtUtc,
        DateTimeOffset? DueAtUtc,
        DateTimeOffset? ReviewedAtUtc);
}

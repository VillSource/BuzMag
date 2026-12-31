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
using Villsource.BuzMag.Approval.Domain.Documents;
using Villsource.BuzMag.Approval.Domain.Identifiers;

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

        IQueryable<JoinedReview> joined = BuildBaseQuery(dbContext, userId);
        joined = ApplyDocumentFilters(joined, query);
        joined = ApplyStatusFilters(joined, query);
        joined = ApplyOverdueFilter(joined, query.OverdueOnly, nowUtc);
        joined = ApplyKeywordFilter(joined, query.Keyword);

        IQueryable<InboxHistoryRow> projected = ProjectRows(joined);

        PagedResponse<InboxHistoryRow> page = await projected
            .ToPagedResponseAsync(query, cancellationToken)
            .ConfigureAwait(false);

        List<ApprovalInboxHistoryItemDto> items = page.Items
            .Select(row => MapToDto(row, nowUtc))
            .ToList();

        return new PagedResponse<ApprovalInboxHistoryItemDto>
        {
            Items = items,
            PageNumber = page.PageNumber,
            PageSize = page.PageSize,
            TotalCount = page.TotalCount,
            TotalPages = page.TotalPages,
        };
    }

    private static IQueryable<JoinedReview> BuildBaseQuery(ApprovalDbContext dbContext, string userId)
    {
        return from review in dbContext.ApprovalReviews.AsNoTracking()
               join doc in dbContext.ApprovalDocuments.AsNoTracking() on review.ApprovalDocumentId equals doc.Id
               join stage in dbContext.ApprovalStages.AsNoTracking() on review.ApprovalStageId equals stage.Id
               where review.ReviewerUserId == userId
                     && !doc.IsDeleted
               select new JoinedReview
               {
                   Review = review,
                   Document = doc,
                   Stage = stage,
               };
    }

    private static IQueryable<JoinedReview> ApplyDocumentFilters(
        IQueryable<JoinedReview> joined,
        ListApprovalInboxHistoryQuery query)
    {
        if (!string.IsNullOrWhiteSpace(query.Source))
        {
            string source = query.Source.Trim();
            joined = joined.Where(x => x.Document.Source == source);
        }

        if (!string.IsNullOrWhiteSpace(query.DocumentType))
        {
            string documentType = query.DocumentType.Trim();
            joined = joined.Where(x => x.Document.DocumentType == documentType);
        }

        return joined;
    }

    private static IQueryable<JoinedReview> ApplyStatusFilters(
        IQueryable<JoinedReview> joined,
        ListApprovalInboxHistoryQuery query)
    {
        if (query.Status.HasValue)
        {
            ApprovalDocumentStatus status = query.Status.Value;
            joined = joined.Where(x => x.Document.Status == status);
        }

        if (query.ReviewStatus.HasValue)
        {
            ApprovalReviewStatus reviewStatus = query.ReviewStatus.Value;
            joined = joined.Where(x => x.Review.Status == reviewStatus);
        }

        return joined;
    }

    private static IQueryable<JoinedReview> ApplyOverdueFilter(
        IQueryable<JoinedReview> joined,
        bool? overdueOnly,
        DateTimeOffset nowUtc)
    {
        if (overdueOnly != true)
        {
            return joined;
        }

        return joined.Where(x =>
            x.Review.DueAtUtc != null &&
            ((x.Review.ReviewedAtUtc != null && x.Review.ReviewedAtUtc > x.Review.DueAtUtc) ||
             (x.Review.ReviewedAtUtc == null && x.Review.DueAtUtc < nowUtc)));
    }

    private static IQueryable<JoinedReview> ApplyKeywordFilter(
        IQueryable<JoinedReview> joined,
        string? keyword)
    {
        if (string.IsNullOrWhiteSpace(keyword))
        {
            return joined;
        }

        string pattern = ApprovalPagedResponseHelper.BuildILikePattern(keyword);
        return joined.Where(x =>
            EF.Functions.ILike(x.Document.DocumentNo, pattern, "\\") ||
            EF.Functions.ILike(x.Document.Title, pattern, "\\") ||
            (x.Document.AnchorName != null && EF.Functions.ILike(x.Document.AnchorName, pattern, "\\")) ||
            (x.Document.InitiatorName != null && EF.Functions.ILike(x.Document.InitiatorName, pattern, "\\")));
    }

    private static IQueryable<InboxHistoryRow> ProjectRows(IQueryable<JoinedReview> joined)
    {
        return joined
            .OrderByDescending(x => x.Review.ReviewedAtUtc ?? x.Review.AssignedAtUtc)
            .ThenByDescending(x => x.Review.AssignedAtUtc)
            .Select(x => new InboxHistoryRow(
                x.Review.ReferenceId,
                x.Document.ReferenceId,
                x.Stage.ReferenceId,
                x.Document.Source,
                x.Document.DocumentType,
                x.Document.DocumentNo,
                x.Document.SourceDocumentRefId,
                x.Document.SourceUrl,
                x.Document.Title,
                x.Stage.StageName,
                x.Stage.Instructions,
                x.Stage.Mode,
                x.Document.AnchorPersonRefId,
                x.Document.AnchorName,
                x.Document.InitiatorPersonRefId,
                x.Document.InitiatorName,
                x.Document.IsOnBehalf,
                x.Review.ResolvedByRule,
                x.Review.DelegatedFromPersonRefId,
                x.Review.DelegatedFromName,
                x.Document.Status,
                x.Document.BusinessStatus,
                x.Review.Status,
                x.Review.Decision,
                x.Review.IsCustomAction,
                x.Review.Comment,
                x.Document.Payload,
                x.Review.AssignedAtUtc,
                x.Review.DueAtUtc,
                x.Review.ReviewedAtUtc));
    }

    private static ApprovalInboxHistoryItemDto MapToDto(InboxHistoryRow row, DateTimeOffset nowUtc)
    {
        using JsonDocument payloadDoc = row.Payload;

        return new ApprovalInboxHistoryItemDto(
            ReviewRefId: row.ReviewRefId.Value,
            DocumentRefId: row.DocumentRefId.Value,
            StageRefId: row.StageRefId.Value,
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
            IsOverdue: IsHistoryItemOverdue(row.DueAtUtc, row.ReviewedAtUtc, nowUtc));
    }

    private static bool IsHistoryItemOverdue(
        DateTimeOffset? dueAtUtc,
        DateTimeOffset? reviewedAtUtc,
        DateTimeOffset nowUtc)
    {
        if (!dueAtUtc.HasValue)
        {
            return false;
        }

        return reviewedAtUtc.HasValue
            ? reviewedAtUtc.Value > dueAtUtc.Value
            : dueAtUtc.Value < nowUtc;
    }

    private sealed class JoinedReview
    {
        public required ApprovalReview Review { get; init; }
        public required ApprovalDocument Document { get; init; }
        public required ApprovalStage Stage { get; init; }
    }

    private sealed record InboxHistoryRow(
        ApprovalReviewRefId ReviewRefId,
        ApprovalDocumentRefId DocumentRefId,
        ApprovalStageRefId StageRefId,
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

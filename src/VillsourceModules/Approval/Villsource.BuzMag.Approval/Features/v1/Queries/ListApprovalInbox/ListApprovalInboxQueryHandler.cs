using System.Text.Json;
using FSH.Framework.Core.Context;
using FSH.Framework.Shared.Persistence;
using Mediator;
using Microsoft.EntityFrameworkCore;
using Villsource.BuzMag.Approval.Contracts.Constants;
using Villsource.BuzMag.Approval.Contracts.Dtos;
using Villsource.BuzMag.Approval.Contracts.v1;
using Villsource.BuzMag.Approval.Data;
using Villsource.BuzMag.Approval.Domain.Documents;
using Villsource.BuzMag.Approval.Domain.Identifiers;

namespace Villsource.BuzMag.Approval.Features.v1.Queries.ListApprovalInbox;

public sealed class ListApprovalInboxQueryHandler(
    ApprovalDbContext dbContext,
    ICurrentUser currentUser)
    : IQueryHandler<ListApprovalInboxQuery, PagedResponse<ApprovalInboxItemDto>>
{
    public async ValueTask<PagedResponse<ApprovalInboxItemDto>> Handle(
        ListApprovalInboxQuery query,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(query);

        string userId = ApprovalQueryAuthorizationHelper.RequireCurrentUserId(currentUser);
        DateTimeOffset nowUtc = DateTimeOffset.UtcNow;

        IQueryable<JoinedReview> joined = BuildBaseQuery(dbContext, userId);
        joined = ApplyFilters(joined, query, nowUtc);
        joined = ApplyKeywordFilter(joined, query.Keyword);

        IQueryable<InboxRow> projected = ProjectRows(joined);

        PagedResponse<InboxRow> page = await ApprovalPagedResponseHelper
            .CreateAsync(projected, query.PageNumber, query.PageSize, cancellationToken)
            .ConfigureAwait(false);

        List<ApprovalInboxItemDto> items = page.Items
            .Select(row => MapToDto(row, nowUtc))
            .ToList();

        return new PagedResponse<ApprovalInboxItemDto>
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
                     && review.Status == ApprovalReviewStatus.Pending
                     && !doc.IsDeleted
                     && (doc.Status == ApprovalDocumentStatus.Submitted || doc.Status == ApprovalDocumentStatus.InReview)
               select new JoinedReview
               {
                   Review = review,
                   Document = doc,
                   Stage = stage,
               };
    }

    private static IQueryable<JoinedReview> ApplyFilters(
        IQueryable<JoinedReview> joined,
        ListApprovalInboxQuery query,
        DateTimeOffset nowUtc)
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

        if (query.OverdueOnly == true)
        {
            joined = joined.Where(x => x.Review.DueAtUtc != null && x.Review.DueAtUtc < nowUtc);
        }

        return joined;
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

    private static IQueryable<InboxRow> ProjectRows(IQueryable<JoinedReview> joined)
    {
        return joined
            .OrderBy(x => x.Review.DueAtUtc == null)
            .ThenBy(x => x.Review.DueAtUtc)
            .ThenByDescending(x => x.Review.AssignedAtUtc)
            .Select(x => new InboxRow(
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
                x.Document.Payload,
                x.Review.AssignedAtUtc,
                x.Review.DueAtUtc));
    }

    private static ApprovalInboxItemDto MapToDto(InboxRow row, DateTimeOffset nowUtc)
    {
        using JsonDocument payloadDoc = row.Payload;

        return new ApprovalInboxItemDto(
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
            Payload: payloadDoc.RootElement.Clone(),
            AssignedAtUtc: row.AssignedAtUtc,
            DueAtUtc: row.DueAtUtc,
            IsOverdue: row.DueAtUtc.HasValue && row.DueAtUtc.Value < nowUtc);
    }

    private sealed class JoinedReview
    {
        public required ApprovalReview Review { get; init; }
        public required ApprovalDocument Document { get; init; }
        public required ApprovalStage Stage { get; init; }
    }

    private sealed record InboxRow(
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
        JsonDocument Payload,
        DateTimeOffset AssignedAtUtc,
        DateTimeOffset? DueAtUtc);
}

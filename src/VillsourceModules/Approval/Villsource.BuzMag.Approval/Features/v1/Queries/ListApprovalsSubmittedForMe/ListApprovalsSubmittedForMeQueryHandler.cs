using FSH.Framework.Core.Context;
using FSH.Framework.Shared.Persistence;
using Mediator;
using Microsoft.EntityFrameworkCore;
using Villsource.BuzMag.Approval.Contracts.Constants;
using Villsource.BuzMag.Approval.Contracts.Dtos;
using Villsource.BuzMag.Approval.Contracts.v1;
using Villsource.BuzMag.Approval.Data;
using Villsource.BuzMag.Approval.Domain.Documents;
using Villsource.BuzMag.Approval.Features.v1.Queries.ListMySubmittedApprovals;
using Villsource.BuzMag.People.Contracts.Services;
using Villsource.BuzMag.People.Contracts.Services.Dtos;

namespace Villsource.BuzMag.Approval.Features.v1.Queries.ListApprovalsSubmittedForMe;

public sealed class ListApprovalsSubmittedForMeQueryHandler(
    ApprovalDbContext dbContext,
    ICurrentUser currentUser,
    IPeopleDirectoryService peopleDirectoryService)
    : IQueryHandler<ListApprovalsSubmittedForMeQuery, PagedResponse<ApprovalDocumentSummaryDto>>
{
    public async ValueTask<PagedResponse<ApprovalDocumentSummaryDto>> Handle(
        ListApprovalsSubmittedForMeQuery query,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(query);

        string userId = ApprovalQueryAuthorizationHelper.RequireCurrentUserId(currentUser);

        PersonDirectoryDto? callerPerson = await peopleDirectoryService
            .GetPersonByUserIdAsync(userId, cancellationToken: cancellationToken)
            .ConfigureAwait(false);

        string? personRefId = callerPerson?.PersonRefId;

        IQueryable<ApprovalDocument> q = dbContext.ApprovalDocuments
            .AsNoTracking()
            .Where(d => d.IsOnBehalf &&
                        (d.AnchorUserId == userId || (personRefId != null && d.AnchorPersonRefId == personRefId)));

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
                (d.InitiatorName != null && EF.Functions.ILike(d.InitiatorName, pattern, "\\")));
        }

        IQueryable<ListMySubmittedApprovalsQueryHandler.DocumentSummaryRow> projected = q
            .OrderByDescending(d => d.SubmittedAtUtc)
            .ThenByDescending(d => d.Id)
            .Select(d => new ListMySubmittedApprovalsQueryHandler.DocumentSummaryRow(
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

        PagedResponse<ListMySubmittedApprovalsQueryHandler.DocumentSummaryRow> page = await ApprovalPagedResponseHelper
            .CreateAsync(projected, query.PageNumber, query.PageSize, cancellationToken)
            .ConfigureAwait(false);

        Dictionary<Guid, List<string>> pendingReviewersByDoc = await ListMySubmittedApprovalsQueryHandler
            .LoadPendingReviewerNamesAsync(dbContext, page.Items.Select(x => x.Id).ToList(), cancellationToken)
            .ConfigureAwait(false);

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
}

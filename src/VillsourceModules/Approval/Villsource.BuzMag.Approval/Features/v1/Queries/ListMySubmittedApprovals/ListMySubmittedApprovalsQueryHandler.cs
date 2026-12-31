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
    public ValueTask<PagedResponse<ApprovalDocumentSummaryDto>> Handle(
        ListMySubmittedApprovalsQuery query,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(query);

        string userId = ApprovalQueryAuthorizationHelper.RequireCurrentUserId(currentUser);

        IQueryable<ApprovalDocument> q = dbContext.ApprovalDocuments
            .AsNoTracking()
            .Where(d => d.InitiatorUserId == userId);

        q = ApplyScopeFilter(q, query.Scope);
        q = ApprovalDocumentSummaryQueryHelper.ApplyCommonDocumentFilters(
            q,
            query.Source,
            query.DocumentType,
            query.Status);
        q = ApplyKeywordFilter(q, query.Keyword);

        return new ValueTask<PagedResponse<ApprovalDocumentSummaryDto>>(
            ApprovalDocumentSummaryQueryHelper.BuildPagedSummaryResponseAsync(
                dbContext,
                q,
                query.PageNumber,
                query.PageSize,
                cancellationToken));
    }

    private static IQueryable<ApprovalDocument> ApplyScopeFilter(
        IQueryable<ApprovalDocument> query,
        ApprovalSubmissionScope scope)
    {
        return scope switch
        {
            ApprovalSubmissionScope.Self => query.Where(d => !d.IsOnBehalf),
            ApprovalSubmissionScope.OnBehalfOfOthers => query.Where(d => d.IsOnBehalf),
            _ => query,
        };
    }

    private static IQueryable<ApprovalDocument> ApplyKeywordFilter(
        IQueryable<ApprovalDocument> query,
        string? keyword)
    {
        if (string.IsNullOrWhiteSpace(keyword))
        {
            return query;
        }

        string pattern = ApprovalPagedResponseHelper.BuildILikePattern(keyword);
        return query.Where(d =>
            EF.Functions.ILike(d.DocumentNo, pattern, "\\") ||
            EF.Functions.ILike(d.Title, pattern, "\\") ||
            (d.AnchorName != null && EF.Functions.ILike(d.AnchorName, pattern, "\\")));
    }
}

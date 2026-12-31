using FSH.Framework.Core.Context;
using FSH.Framework.Shared.Persistence;
using Mediator;
using Microsoft.EntityFrameworkCore;
using Villsource.BuzMag.Approval.Contracts.Dtos;
using Villsource.BuzMag.Approval.Contracts.v1;
using Villsource.BuzMag.Approval.Data;
using Villsource.BuzMag.Approval.Domain.Documents;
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

        q = ApprovalDocumentSummaryQueryHelper.ApplyCommonDocumentFilters(
            q,
            query.Source,
            query.DocumentType,
            query.Status);

        q = ApplyKeywordFilter(q, query.Keyword);

        return await ApprovalDocumentSummaryQueryHelper
            .BuildPagedSummaryResponseAsync(dbContext, q, query.PageNumber, query.PageSize, cancellationToken)
            .ConfigureAwait(false);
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
            (d.InitiatorName != null && EF.Functions.ILike(d.InitiatorName, pattern, "\\")));
    }
}

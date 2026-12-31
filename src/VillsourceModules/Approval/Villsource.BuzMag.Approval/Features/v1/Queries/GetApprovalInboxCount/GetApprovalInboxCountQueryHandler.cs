using FSH.Framework.Core.Context;
using Mediator;
using Microsoft.EntityFrameworkCore;
using Villsource.BuzMag.Approval.Contracts.Constants;
using Villsource.BuzMag.Approval.Contracts.Dtos;
using Villsource.BuzMag.Approval.Contracts.v1;
using Villsource.BuzMag.Approval.Data;
using Villsource.BuzMag.Approval.Domain.Documents;

namespace Villsource.BuzMag.Approval.Features.v1.Queries.GetApprovalInboxCount;

public sealed class GetApprovalInboxCountQueryHandler(
    ApprovalDbContext dbContext,
    ICurrentUser currentUser)
    : IQueryHandler<GetApprovalInboxCountQuery, ApprovalInboxCountDto>
{
    public async ValueTask<ApprovalInboxCountDto> Handle(
        GetApprovalInboxCountQuery query,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(query);

        string userId = ApprovalQueryAuthorizationHelper.RequireCurrentUserId(currentUser);
        DateTimeOffset nowUtc = DateTimeOffset.UtcNow;

        IQueryable<ApprovalReview> activeInbox =
            from review in dbContext.ApprovalReviews.AsNoTracking()
            join doc in dbContext.ApprovalDocuments.AsNoTracking() on review.ApprovalDocumentId equals doc.Id
            where review.ReviewerUserId == userId
                  && review.Status == ApprovalReviewStatus.Pending
                  && !doc.IsDeleted
                  && (doc.Status == ApprovalDocumentStatus.Submitted || doc.Status == ApprovalDocumentStatus.InReview)
            select review;

        var counts = await activeInbox
            .GroupBy(_ => 1)
            .Select(g => new
            {
                Total = g.Count(),
                Overdue = g.Count(r => r.DueAtUtc != null && r.DueAtUtc < nowUtc),
            })
            .FirstOrDefaultAsync(cancellationToken)
            .ConfigureAwait(false);

        return new ApprovalInboxCountDto(counts?.Total ?? 0, counts?.Overdue ?? 0);
    }
}

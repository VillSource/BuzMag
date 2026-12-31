using FSH.Framework.Core.Context;
using FSH.Framework.Core.Exceptions;
using Mediator;
using Microsoft.EntityFrameworkCore;
using Villsource.BuzMag.Approval.Contracts.Dtos;
using Villsource.BuzMag.Approval.Contracts.v1;
using Villsource.BuzMag.Approval.Data;
using Villsource.BuzMag.Approval.Domain.Documents;
using Villsource.BuzMag.Approval.Domain.Identifiers;
using Villsource.BuzMag.Approval.Services;
using Villsource.BuzMag.Approval.Services.Internal;
using Villsource.BuzMag.People.Contracts.Services;

namespace Villsource.BuzMag.Approval.Features.v1.Queries.GetApprovalLogs;

public sealed class GetApprovalLogsQueryHandler(
    ApprovalDbContext dbContext,
    ICurrentUser currentUser,
    IPeopleDirectoryService peopleDirectoryService,
    IApprovalDecisionService approvalDecisionService)
    : IQueryHandler<GetApprovalLogsQuery, IReadOnlyList<ApprovalLogItemDto>>
{
    public async ValueTask<IReadOnlyList<ApprovalLogItemDto>> Handle(
        GetApprovalLogsQuery query,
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

        Dictionary<ApprovalStageId, ApprovalStageRefId> stageRefIds = document.Stages.ToDictionary(s => s.Id, s => s.ReferenceId);
        Dictionary<ApprovalReviewId, ApprovalReviewRefId> reviewRefIds = document.Reviews.ToDictionary(r => r.Id, r => r.ReferenceId);

        List<ApprovalLog> logs = await dbContext.ApprovalLogs
            .AsNoTracking()
            .Where(l => l.ApprovalDocumentId == document.Id)
            .OrderBy(l => l.SequenceNo)
            .ToListAsync(cancellationToken)
            .ConfigureAwait(false);

        return logs
            .Select(log => ApprovalDocumentMapper.ToLogItemDto(
                log,
                TryResolve(stageRefIds, log.ApprovalStageId),
                TryResolve(reviewRefIds, log.ApprovalReviewId)))
            .ToList();
    }

    private static TValue? TryResolve<TKey, TValue>(
        Dictionary<TKey, TValue> lookup,
        TKey? key)
        where TKey : struct
        where TValue : struct =>
        key.HasValue && lookup.TryGetValue(key.Value, out TValue value)
            ? value
            : null;
}

using FSH.Framework.Core.Exceptions;
using Villsource.BuzMag.Approval.Contracts.Constants;
using Villsource.BuzMag.Approval.Domain.Documents;
using Villsource.BuzMag.Organization.Contracts.Services.Dtos;
using Villsource.BuzMag.People.Contracts.Services.Dtos;

namespace Villsource.BuzMag.Approval.Services;

public sealed partial class ApprovalDecisionService
{
    private async Task<ApprovalReview?> FindActiveStageReviewIfOpenAsync(
        ApprovalDocument document,
        ApprovalStage? activeStage,
        string currentUserId,
        PersonDirectoryDto? callerPerson,
        CancellationToken cancellationToken)
    {
        if (document.IsTerminal || activeStage is null)
        {
            return null;
        }

        (ApprovalReview? matchedReview, _) = await FindCallerPendingReviewAsync(
            document,
            activeStage,
            currentUserId,
            callerPerson,
            requestedReviewRefId: null,
            cancellationToken).ConfigureAwait(false);

        return matchedReview;
    }

    private async Task<AuthorizedReviewContext> ResolveAuthorizedReviewAsync(
        ApprovalDocument document,
        ApprovalStage activeStage,
        string currentUserId,
        string? requestedReviewRefId,
        CancellationToken cancellationToken)
    {
        PersonDirectoryDto? callerPerson = await peopleDirectoryService
            .GetPersonByUserIdAsync(currentUserId, cancellationToken: cancellationToken)
            .ConfigureAwait(false);

        (ApprovalReview? matchedReview, string? onBehalfOfPersonRefId) = await FindCallerPendingReviewAsync(
            document,
            activeStage,
            currentUserId,
            callerPerson,
            requestedReviewRefId,
            cancellationToken).ConfigureAwait(false);

        if (matchedReview is null)
        {
            throw new ForbiddenException("You do not have an active review assignment for this document.");
        }

        return new AuthorizedReviewContext(callerPerson, matchedReview, onBehalfOfPersonRefId);
    }

    private async Task<CommentActorContext> EnsureCallerCanCommentAsync(
        ApprovalDocument document,
        string currentUserId,
        CancellationToken cancellationToken)
    {
        PersonDirectoryDto? callerPerson = await peopleDirectoryService
            .GetPersonByUserIdAsync(currentUserId, cancellationToken: cancellationToken)
            .ConfigureAwait(false);

        ApprovalStage? activeStage = GetActivePendingStage(document);
        ApprovalReview? matchedReview = await FindActiveStageReviewIfOpenAsync(
            document,
            activeStage,
            currentUserId,
            callerPerson,
            cancellationToken).ConfigureAwait(false);

        if (matchedReview is null && !IsDocumentParticipant(document, currentUserId))
        {
            throw new ForbiddenException("You are not authorized to comment on this approval document.");
        }

        return new CommentActorContext(
            ActorPersonRefId: callerPerson?.PersonRefId,
            ActorDisplayName: ResolveActorDisplayName(callerPerson, currentUserId),
            ActiveStage: activeStage,
            MatchedReview: matchedReview);
    }

    private static void EnsureCallerCanWithdraw(ApprovalDocument document, string currentUserId)
    {
        if (!IsSubmitterOrSubject(document, currentUserId))
        {
            throw new ForbiddenException("Only the submitter or document subject can withdraw this approval document.");
        }

        ApprovalStage? activeStage = GetActivePendingStage(document);
        if (activeStage is not null && !activeStage.AllowWithdrawal)
        {
            throw new ForbiddenException($"Withdrawal is not allowed during stage '{activeStage.StageName}'.");
        }
    }

    private async Task<(ApprovalReview? Review, string? OnBehalfOfPersonRefId)> FindCallerPendingReviewAsync(
        ApprovalDocument document,
        ApprovalStage activeStage,
        string currentUserId,
        PersonDirectoryDto? callerPerson,
        string? requestedReviewRefId,
        CancellationToken cancellationToken)
    {
        List<ApprovalReview> candidates = FilterCandidatePendingReviews(document, activeStage, requestedReviewRefId);
        if (candidates.Count == 0)
        {
            return (null, null);
        }

        // 1. Direct ApprovalReview match.
        ApprovalReview? directMatch = TryMatchDirectPendingReview(candidates, currentUserId);
        if (directMatch is not null)
        {
            return (directMatch, directMatch.DelegatedFromPersonRefId);
        }

        // 2. Dynamic post-open delegation fallback: verify if caller's active position currently holds
        //    delegated authority from any pending reviewer's position for this DocumentType.
        return await TryMatchDelegatedPendingReviewAsync(
            document,
            candidates,
            callerPerson,
            cancellationToken).ConfigureAwait(false);
    }

    private static List<ApprovalReview> FilterCandidatePendingReviews(
        ApprovalDocument document,
        ApprovalStage activeStage,
        string? requestedReviewRefId)
    {
        IEnumerable<ApprovalReview> query = document.Reviews.Where(
            r => r.ApprovalStageId == activeStage.Id && r.Status == ApprovalReviewStatus.Pending);

        if (!string.IsNullOrWhiteSpace(requestedReviewRefId))
        {
            string trimmedReviewRef = requestedReviewRefId.Trim();
            query = query.Where(r => string.Equals(r.ReferenceId, trimmedReviewRef, StringComparison.OrdinalIgnoreCase));
        }

        return query.OrderBy(r => r.AssignedAtUtc).ToList();
    }

    private static ApprovalReview? TryMatchDirectPendingReview(
        List<ApprovalReview> candidates,
        string currentUserId) =>
        candidates.FirstOrDefault(
            r => string.Equals(r.ReviewerUserId, currentUserId, StringComparison.OrdinalIgnoreCase));

    private async Task<(ApprovalReview? Review, string? OnBehalfOfPersonRefId)> TryMatchDelegatedPendingReviewAsync(
        ApprovalDocument document,
        List<ApprovalReview> candidates,
        PersonDirectoryDto? callerPerson,
        CancellationToken cancellationToken)
    {
        string? callerPositionRefId = callerPerson?.PrimarySeat?.PositionRefId;
        if (string.IsNullOrWhiteSpace(callerPositionRefId))
        {
            return (null, null);
        }

        IReadOnlyList<ResolvedDelegationDto> activeDelegators = await LoadActiveDelegatorsOrEmptyAsync(
            callerPositionRefId,
            document.DocumentType,
            cancellationToken).ConfigureAwait(false);

        if (activeDelegators.Count == 0)
        {
            return (null, null);
        }

        List<string> delegatorPositionRefIds = activeDelegators
            .Select(d => d.DelegatorPosition.RefId)
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .ToList();

        IReadOnlyDictionary<string, IReadOnlyList<PositionIncumbentWorkerDto>> delegatorIncumbents =
            await peopleDirectoryService
                .GetIncumbentsByPositionRefIdsAsync(
                    delegatorPositionRefIds,
                    includeActing: true,
                    cancellationToken: cancellationToken)
                .ConfigureAwait(false);

        (HashSet<string> delegatorUserIds, HashSet<string> delegatorPersonRefIds) =
            CollectDelegatorIdentifiers(delegatorIncumbents);

        ApprovalReview? delegatedMatch = FindDelegatedReviewMatch(
            candidates,
            delegatorUserIds,
            delegatorPersonRefIds);

        if (delegatedMatch is null)
        {
            return (null, null);
        }

        return (delegatedMatch, delegatedMatch.ReviewerPersonRefId ?? delegatedMatch.DelegatedFromPersonRefId);
    }

    private async Task<IReadOnlyList<ResolvedDelegationDto>> LoadActiveDelegatorsOrEmptyAsync(
        string callerPositionRefId,
        string documentTypeCode,
        CancellationToken cancellationToken)
    {
        try
        {
            return await chainOfCommandService
                .ResolveActiveDelegatorsAsync(
                    callerPositionRefId,
                    documentTypeCode: documentTypeCode,
                    cancellationToken: cancellationToken)
                .ConfigureAwait(false);
        }
        catch (NotFoundException)
        {
            return [];
        }
    }

    private static (HashSet<string> UserIds, HashSet<string> PersonRefIds) CollectDelegatorIdentifiers(
        IReadOnlyDictionary<string, IReadOnlyList<PositionIncumbentWorkerDto>> delegatorIncumbents)
    {
        var userIds = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        var personRefIds = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

        foreach (WorkerDirectoryDto worker in delegatorIncumbents.Values
                     .SelectMany(incumbents => incumbents)
                     .Select(incumbent => incumbent.Worker))
        {
            if (!string.IsNullOrWhiteSpace(worker.UserId))
            {
                userIds.Add(worker.UserId);
            }

            if (!string.IsNullOrWhiteSpace(worker.PersonRefId))
            {
                personRefIds.Add(worker.PersonRefId);
            }
        }

        return (userIds, personRefIds);
    }

    private static ApprovalReview? FindDelegatedReviewMatch(
        List<ApprovalReview> candidates,
        HashSet<string> delegatorUserIds,
        HashSet<string> delegatorPersonRefIds) =>
        candidates.FirstOrDefault(r =>
            delegatorUserIds.Contains(r.ReviewerUserId) ||
            (!string.IsNullOrWhiteSpace(r.ReviewerPersonRefId) && delegatorPersonRefIds.Contains(r.ReviewerPersonRefId)));

    private static ApprovalStage? GetActivePendingStage(ApprovalDocument document) =>
        document.Stages
            .Where(s => s.Status == ApprovalStageStatus.Pending)
            .OrderByDescending(s => s.StageOrder)
            .FirstOrDefault();

    private static bool IsSubmitterOrSubject(ApprovalDocument document, string userId) =>
        string.Equals(document.InitiatorUserId, userId, StringComparison.OrdinalIgnoreCase) ||
        (!string.IsNullOrWhiteSpace(document.AnchorUserId) &&
         string.Equals(document.AnchorUserId, userId, StringComparison.OrdinalIgnoreCase));

    private static bool IsDocumentParticipant(ApprovalDocument document, string userId) =>
        IsSubmitterOrSubject(document, userId) ||
        document.Reviews.Any(r =>
            string.Equals(r.ReviewerUserId, userId, StringComparison.OrdinalIgnoreCase) ||
            (!string.IsNullOrWhiteSpace(r.ActionedByUserId) &&
             string.Equals(r.ActionedByUserId, userId, StringComparison.OrdinalIgnoreCase)));

    private static bool CanCallerWithdraw(ApprovalDocument document, ApprovalStage? activeStage, string userId) =>
        !document.IsTerminal &&
        IsSubmitterOrSubject(document, userId) &&
        (activeStage is null || activeStage.AllowWithdrawal);

    private static bool IsTerminalStatus(ApprovalDocumentStatus status) =>
        status is ApprovalDocumentStatus.Approved
            or ApprovalDocumentStatus.Rejected
            or ApprovalDocumentStatus.Returned
            or ApprovalDocumentStatus.Withdrawn
            or ApprovalDocumentStatus.Cancelled
            or ApprovalDocumentStatus.Faulted;

    private string RequireCurrentUserId()
    {
        if (!currentUser.IsAuthenticated())
        {
            throw new ForbiddenException("An authenticated user is required to perform approval actions.");
        }

        Guid userId = currentUser.GetUserId();
        if (userId == Guid.Empty)
        {
            throw new ForbiddenException("Current user identifier could not be resolved.");
        }

        return userId.ToString();
    }

    private sealed record AuthorizedReviewContext(
        PersonDirectoryDto? CallerPerson,
        ApprovalReview Review,
        string? OnBehalfOfPersonRefId);

    private sealed record CommentActorContext(
        string? ActorPersonRefId,
        string ActorDisplayName,
        ApprovalStage? ActiveStage,
        ApprovalReview? MatchedReview);
}

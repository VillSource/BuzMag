using FSH.Framework.Core.Context;
using FSH.Framework.Core.Exceptions;
using FSH.Framework.Shared.Constants;
using Villsource.BuzMag.Approval.Contracts.Constants;
using Villsource.BuzMag.Approval.Contracts.Dtos;
using Villsource.BuzMag.Approval.Domain.Documents;
using Villsource.BuzMag.Approval.Services;
using Villsource.BuzMag.People.Contracts.Services;
using Villsource.BuzMag.People.Contracts.Services.Dtos;

namespace Villsource.BuzMag.Approval.Features.v1.Queries;

internal static class ApprovalQueryAuthorizationHelper
{
    public static string RequireCurrentUserId(ICurrentUser currentUser)
    {
        ArgumentNullException.ThrowIfNull(currentUser);

        if (!currentUser.IsAuthenticated())
        {
            throw new UnauthorizedException("Authentication is required to access approvals.");
        }

        Guid userId = currentUser.GetUserId();
        if (userId == Guid.Empty)
        {
            throw new UnauthorizedException("Current user identifier could not be resolved.");
        }

        return userId.ToString();
    }

    public static Task EnsureCanViewAsync(
        ApprovalDocument document,
        ICurrentUser currentUser,
        IPeopleDirectoryService peopleDirectoryService,
        IApprovalDecisionService approvalDecisionService,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(document);
        ArgumentNullException.ThrowIfNull(currentUser);
        ArgumentNullException.ThrowIfNull(peopleDirectoryService);
        ArgumentNullException.ThrowIfNull(approvalDecisionService);

        string userId = RequireCurrentUserId(currentUser);
        ViewAuthContext context = new(
            DocumentRefId: document.ReferenceId,
            InitiatorUserId: document.InitiatorUserId,
            AnchorUserId: document.AnchorUserId,
            AnchorPersonRefId: document.AnchorPersonRefId,
            IsReviewerParticipant: IsParticipantReviewer(document, userId),
            IsActiveDocument: !document.IsTerminal);

        return EnsureCanViewCoreAsync(
            context,
            userId,
            currentUser,
            peopleDirectoryService,
            approvalDecisionService,
            cancellationToken);
    }

    public static Task EnsureCanViewAsync(
        ApprovalDocumentDetailDto detail,
        ICurrentUser currentUser,
        IPeopleDirectoryService peopleDirectoryService,
        IApprovalDecisionService approvalDecisionService,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(detail);
        ArgumentNullException.ThrowIfNull(currentUser);
        ArgumentNullException.ThrowIfNull(peopleDirectoryService);
        ArgumentNullException.ThrowIfNull(approvalDecisionService);

        string userId = RequireCurrentUserId(currentUser);
        ViewAuthContext context = new(
            DocumentRefId: detail.DocumentRefId,
            InitiatorUserId: detail.InitiatorUserId,
            AnchorUserId: detail.AnchorUserId,
            AnchorPersonRefId: detail.AnchorPersonRefId,
            IsReviewerParticipant: IsParticipantReviewer(detail, userId),
            IsActiveDocument: detail.Status is ApprovalDocumentStatus.Submitted or ApprovalDocumentStatus.InReview);

        return EnsureCanViewCoreAsync(
            context,
            userId,
            currentUser,
            peopleDirectoryService,
            approvalDecisionService,
            cancellationToken);
    }

    private static async Task EnsureCanViewCoreAsync(
        ViewAuthContext context,
        string userId,
        ICurrentUser currentUser,
        IPeopleDirectoryService peopleDirectoryService,
        IApprovalDecisionService approvalDecisionService,
        CancellationToken cancellationToken)
    {
        if (currentUser.IsInRole(RoleConstants.Admin) || IsDirectActor(context, userId))
        {
            return;
        }

        if (await IsAnchorPersonAsync(
                context.AnchorPersonRefId,
                userId,
                peopleDirectoryService,
                cancellationToken).ConfigureAwait(false))
        {
            return;
        }

        if (await CanActOnActiveDocumentAsync(
                context,
                approvalDecisionService,
                cancellationToken).ConfigureAwait(false))
        {
            return;
        }

        throw new ForbiddenException("You do not have permission to view this approval document.");
    }

    private static bool IsParticipantReviewer(ApprovalDocument document, string userId)
    {
        return document.Reviews.Any(r =>
            EqualsIgnoreCase(r.ReviewerUserId, userId) ||
            EqualsIgnoreCase(r.ActionedByUserId, userId));
    }

    private static bool IsParticipantReviewer(ApprovalDocumentDetailDto detail, string userId)
    {
        return detail.Stages
            .SelectMany(s => s.Reviews)
            .Any(r => EqualsIgnoreCase(r.ReviewerUserId, userId));
    }

    private static bool IsDirectActor(ViewAuthContext context, string userId)
    {
        return EqualsIgnoreCase(context.InitiatorUserId, userId) ||
               EqualsIgnoreCase(context.AnchorUserId, userId) ||
               context.IsReviewerParticipant;
    }

    private static bool EqualsIgnoreCase(string? left, string right)
    {
        return !string.IsNullOrWhiteSpace(left) &&
               string.Equals(left, right, StringComparison.OrdinalIgnoreCase);
    }

    private static async Task<bool> IsAnchorPersonAsync(
        string anchorPersonRefId,
        string userId,
        IPeopleDirectoryService peopleDirectoryService,
        CancellationToken cancellationToken)
    {
        PersonDirectoryDto? callerPerson = await peopleDirectoryService
            .GetPersonByUserIdAsync(userId, cancellationToken: cancellationToken)
            .ConfigureAwait(false);

        return EqualsIgnoreCase(callerPerson?.PersonRefId, anchorPersonRefId);
    }

    private static async Task<bool> CanActOnActiveDocumentAsync(
        ViewAuthContext context,
        IApprovalDecisionService approvalDecisionService,
        CancellationToken cancellationToken)
    {
        if (!context.IsActiveDocument)
        {
            return false;
        }

        AvailableApprovalActionsDto actions = await approvalDecisionService
            .GetAvailableActionsForCurrentUserAsync(context.DocumentRefId, cancellationToken)
            .ConfigureAwait(false);

        return actions.CanAct;
    }

    private readonly record struct ViewAuthContext(
        string DocumentRefId,
        string InitiatorUserId,
        string? AnchorUserId,
        string AnchorPersonRefId,
        bool IsReviewerParticipant,
        bool IsActiveDocument);
}

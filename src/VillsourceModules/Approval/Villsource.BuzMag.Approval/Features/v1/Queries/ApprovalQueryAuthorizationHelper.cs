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

    public static async Task EnsureCanViewAsync(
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

        if (currentUser.IsInRole(RoleConstants.Admin))
        {
            return;
        }

        if (string.Equals(document.InitiatorUserId, userId, StringComparison.OrdinalIgnoreCase) ||
            (!string.IsNullOrWhiteSpace(document.AnchorUserId) &&
             string.Equals(document.AnchorUserId, userId, StringComparison.OrdinalIgnoreCase)))
        {
            return;
        }

        if (document.Reviews.Any(r =>
                string.Equals(r.ReviewerUserId, userId, StringComparison.OrdinalIgnoreCase) ||
                (!string.IsNullOrWhiteSpace(r.ActionedByUserId) &&
                 string.Equals(r.ActionedByUserId, userId, StringComparison.OrdinalIgnoreCase))))
        {
            return;
        }

        PersonDirectoryDto? callerPerson = await peopleDirectoryService
            .GetPersonByUserIdAsync(userId, cancellationToken: cancellationToken)
            .ConfigureAwait(false);

        if (!string.IsNullOrWhiteSpace(callerPerson?.PersonRefId) &&
            string.Equals(document.AnchorPersonRefId, callerPerson.PersonRefId, StringComparison.OrdinalIgnoreCase))
        {
            return;
        }

        if (!document.IsTerminal)
        {
            AvailableApprovalActionsDto actions = await approvalDecisionService
                .GetAvailableActionsForCurrentUserAsync(document.ReferenceId, cancellationToken)
                .ConfigureAwait(false);

            if (actions.CanAct)
            {
                return;
            }
        }

        throw new ForbiddenException("You do not have permission to view this approval document.");
    }

    public static async Task EnsureCanViewAsync(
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

        if (currentUser.IsInRole(RoleConstants.Admin))
        {
            return;
        }

        if (string.Equals(detail.InitiatorUserId, userId, StringComparison.OrdinalIgnoreCase) ||
            (!string.IsNullOrWhiteSpace(detail.AnchorUserId) &&
             string.Equals(detail.AnchorUserId, userId, StringComparison.OrdinalIgnoreCase)))
        {
            return;
        }

        if (detail.Stages.SelectMany(s => s.Reviews).Any(r =>
                string.Equals(r.ReviewerUserId, userId, StringComparison.OrdinalIgnoreCase)))
        {
            return;
        }

        PersonDirectoryDto? callerPerson = await peopleDirectoryService
            .GetPersonByUserIdAsync(userId, cancellationToken: cancellationToken)
            .ConfigureAwait(false);

        if (!string.IsNullOrWhiteSpace(callerPerson?.PersonRefId) &&
            string.Equals(detail.AnchorPersonRefId, callerPerson.PersonRefId, StringComparison.OrdinalIgnoreCase))
        {
            return;
        }

        if (detail.Status is ApprovalDocumentStatus.Submitted or ApprovalDocumentStatus.InReview)
        {
            AvailableApprovalActionsDto actions = await approvalDecisionService
                .GetAvailableActionsForCurrentUserAsync(detail.DocumentRefId, cancellationToken)
                .ConfigureAwait(false);

            if (actions.CanAct)
            {
                return;
            }
        }

        throw new ForbiddenException("You do not have permission to view this approval document.");
    }
}

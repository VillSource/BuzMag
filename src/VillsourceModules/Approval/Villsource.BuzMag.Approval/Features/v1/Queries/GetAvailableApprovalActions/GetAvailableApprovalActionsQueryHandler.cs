using FSH.Framework.Core.Context;
using Mediator;
using Villsource.BuzMag.Approval.Contracts.Dtos;
using Villsource.BuzMag.Approval.Contracts.v1;
using Villsource.BuzMag.Approval.Features.v1.Queries;
using Villsource.BuzMag.Approval.Services;

namespace Villsource.BuzMag.Approval.Features.v1.Queries.GetAvailableApprovalActions;

public sealed class GetAvailableApprovalActionsQueryHandler(
    IApprovalDecisionService approvalDecisionService,
    ICurrentUser currentUser)
    : IQueryHandler<GetAvailableApprovalActionsQuery, AvailableApprovalActionsDto>
{
    public async ValueTask<AvailableApprovalActionsDto> Handle(
        GetAvailableApprovalActionsQuery query,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(query);

        ApprovalQueryAuthorizationHelper.RequireCurrentUserId(currentUser);

        return await approvalDecisionService
            .GetAvailableActionsForCurrentUserAsync(query.DocumentRefId, cancellationToken)
            .ConfigureAwait(false);
    }
}

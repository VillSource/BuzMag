using FSH.Framework.Core.Context;
using FSH.Framework.Core.Exceptions;
using Mediator;
using Villsource.BuzMag.Approval.Contracts.Dtos;
using Villsource.BuzMag.Approval.Contracts.Services;
using Villsource.BuzMag.Approval.Contracts.v1;
using Villsource.BuzMag.Approval.Services;
using Villsource.BuzMag.People.Contracts.Services;

namespace Villsource.BuzMag.Approval.Features.v1.Queries.GetApprovalBySource;

public sealed class GetApprovalBySourceQueryHandler(
    IApprovalService approvalService,
    ICurrentUser currentUser,
    IPeopleDirectoryService peopleDirectoryService,
    IApprovalDecisionService approvalDecisionService)
    : IQueryHandler<GetApprovalBySourceQuery, ApprovalDocumentDetailDto>
{
    public async ValueTask<ApprovalDocumentDetailDto> Handle(
        GetApprovalBySourceQuery query,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(query);

        ApprovalQueryAuthorizationHelper.RequireCurrentUserId(currentUser);

        ApprovalDocumentDetailDto? detail = await approvalService
            .GetBySourceAsync(query.Source, query.DocumentType, query.DocumentNo, cancellationToken)
            .ConfigureAwait(false);

        if (detail is null)
        {
            throw new NotFoundException($"Approval document for '{query.Source}/{query.DocumentType}/{query.DocumentNo}' was not found.");
        }

        await ApprovalQueryAuthorizationHelper.EnsureCanViewAsync(
            detail,
            currentUser,
            peopleDirectoryService,
            approvalDecisionService,
            cancellationToken).ConfigureAwait(false);

        return detail;
    }
}

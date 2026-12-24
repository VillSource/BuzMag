using Mediator;
using Villsource.BuzMag.Organization.Contracts.v1.Positions.Dtos;

namespace Villsource.BuzMag.Organization.Contracts.v1.Positions.Queries;

public sealed record ResolveApprovalAuthorityQuery(
    string PositionRefId,
    string? DocumentTypeCode = null,
    DateTimeOffset? AsOf = null) : IRequest<ApprovalChainDto>;

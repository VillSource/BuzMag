using Mediator;
using Villsource.BuzMag.Organization.Contracts.v1.Positions.Dtos;

namespace Villsource.BuzMag.Organization.Contracts.v1.Positions.Queries;

public sealed record GetPositionLookupsQuery(
    string? LegalEntityRefId = null,
    string? OrgUnitRefId = null,
    bool ActiveOnly = true,
    bool LeadershipOnly = false) : IRequest<IReadOnlyList<PositionLookupDto>>;
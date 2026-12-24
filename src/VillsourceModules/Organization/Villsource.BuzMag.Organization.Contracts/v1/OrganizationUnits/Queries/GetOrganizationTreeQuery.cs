using Mediator;
using Villsource.BuzMag.Organization.Contracts.v1.OrganizationUnits.Dtos;

namespace Villsource.BuzMag.Organization.Contracts.v1.OrganizationUnits.Queries;

public sealed record GetOrganizationTreeQuery(
    string? LegalEntityRefId,
    int? MaxDepth = null,
    bool ActiveOnly = true) : IRequest<IReadOnlyList<OrganizationTreeNodeDto>>;

using Mediator;

namespace Villsource.BuzMag.Organization.Contracts.v1.OrganizationUnits.Commands;

public sealed record AssignManagerPositionCommand(
    string RefId,
    string? ManagerPositionRefId,
    bool AllowExternalManagerPosition = false) : IRequest<string>;
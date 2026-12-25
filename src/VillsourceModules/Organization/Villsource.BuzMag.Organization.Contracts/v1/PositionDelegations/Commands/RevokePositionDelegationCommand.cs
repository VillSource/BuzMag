using Mediator;

namespace Villsource.BuzMag.Organization.Contracts.v1.PositionDelegations.Commands;

public sealed record RevokePositionDelegationCommand(
    string RefId,
    string? RevocationReason = null) : IRequest<string>;
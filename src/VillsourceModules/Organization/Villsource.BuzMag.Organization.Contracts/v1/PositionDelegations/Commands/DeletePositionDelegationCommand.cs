using Mediator;

namespace Villsource.BuzMag.Organization.Contracts.v1.PositionDelegations.Commands;

public sealed record DeletePositionDelegationCommand(string RefId) : IRequest<string>;
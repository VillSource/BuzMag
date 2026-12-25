using Mediator;

namespace Villsource.BuzMag.Organization.Contracts.v1.Positions.Commands;

public sealed record DeactivatePositionCommand(string RefId) : IRequest<string>;
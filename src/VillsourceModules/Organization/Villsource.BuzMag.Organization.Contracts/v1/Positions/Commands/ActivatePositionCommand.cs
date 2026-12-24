using Mediator;

namespace Villsource.BuzMag.Organization.Contracts.v1.Positions.Commands;

public sealed record ActivatePositionCommand(string RefId) : IRequest<string>;
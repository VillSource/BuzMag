using Mediator;

namespace Villsource.BuzMag.Organization.Contracts.v1.CostCenters.Commands;

public sealed record DeactivateCostCenterCommand(string RefId) : IRequest<string>;
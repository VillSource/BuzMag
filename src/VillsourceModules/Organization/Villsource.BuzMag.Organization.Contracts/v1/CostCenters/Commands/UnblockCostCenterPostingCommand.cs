using Mediator;

namespace Villsource.BuzMag.Organization.Contracts.v1.CostCenters.Commands;

public sealed record UnblockCostCenterPostingCommand(string RefId) : IRequest<string>;
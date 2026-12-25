using Mediator;

namespace Villsource.BuzMag.CoreAi.Contracts.v1.ModelConfigs.Commands;

public sealed record AddModelCommand(
    string ProviderRefId,
    string Name,
    string Level) : IRequest<string>;
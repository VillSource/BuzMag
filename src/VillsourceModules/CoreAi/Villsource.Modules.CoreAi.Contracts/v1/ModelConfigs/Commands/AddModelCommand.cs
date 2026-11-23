using Mediator;

namespace Villsource.Modules.CoreAi.Contracts.v1.ModelConfigs.Commands;

public sealed record AddModelCommand(
    string ProviderRefId,
    string Name,
    string Level) : IRequest<string>;
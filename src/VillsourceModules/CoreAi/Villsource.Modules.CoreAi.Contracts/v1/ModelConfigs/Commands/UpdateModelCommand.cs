using Mediator;

namespace Villsource.Modules.CoreAi.Contracts.v1.ModelConfigs.Commands;

public sealed record UpdateModelCommand(
    string ProviderRefId,
    string ModelRefId,
    string Name,
    string Level,
    bool IsActive) : IRequest<string>;
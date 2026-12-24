using Mediator;

namespace Villsource.BuzMag.CoreAi.Contracts.v1.ModelConfigs.Commands;

public sealed record RemoveModelCommand(
    string ProviderRefId,
    string ModelRefId) : IRequest<string>;
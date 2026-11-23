using Mediator;

namespace Villsource.Modules.CoreAi.Contracts.v1.ModelConfigs.Commands;

public sealed record CreateProviderCommand(
    string Name,
    string ApiKey,
    string? BaseUrl = null) : IRequest<string>;
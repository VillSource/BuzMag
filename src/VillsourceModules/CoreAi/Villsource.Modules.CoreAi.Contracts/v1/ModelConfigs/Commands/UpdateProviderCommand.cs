using Mediator;

namespace Villsource.Modules.CoreAi.Contracts.v1.ModelConfigs.Commands;

public sealed record UpdateProviderCommand(
    string RefId,
    string Name,
    string? BaseUrl = null) : IRequest<string>;
using Mediator;

namespace Villsource.BuzMag.CoreAi.Contracts.v1.ModelConfigs.Commands;

public sealed record UpdateProviderCommand(
    string RefId,
    string Name,
    string? BaseUrl = null) : IRequest<string>;
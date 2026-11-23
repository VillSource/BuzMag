using Mediator;

namespace Villsource.Modules.CoreAi.Contracts.v1.ModelConfigs.Commands;

public sealed record SetProviderActiveCommand(
    string RefId,
    bool IsActive) : IRequest<string>;
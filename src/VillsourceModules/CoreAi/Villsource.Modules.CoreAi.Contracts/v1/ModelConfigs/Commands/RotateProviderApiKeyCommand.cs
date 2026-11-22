using Mediator;

namespace Villsource.Modules.CoreAi.Contracts.v1.ModelConfigs.Commands;

public sealed record RotateProviderApiKeyCommand(
    string RefId,
    string ApiKey) : IRequest<string>;
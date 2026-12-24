using Mediator;

namespace Villsource.BuzMag.CoreAi.Contracts.v1.ModelConfigs.Commands;

public sealed record RotateProviderApiKeyCommand(
    string RefId,
    string ApiKey) : IRequest<string>;
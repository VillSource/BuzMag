using Mediator;

namespace Villsource.BuzMag.CoreAi.Contracts.v1.ModelConfigs.Commands;

public sealed record DeleteProviderCommand(string RefId) : IRequest<string>;
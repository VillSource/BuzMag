namespace Villsource.Modules.CoreAi.Features.v1.ModelConfigs.Endpoints;

internal sealed record AddModelRequest(
    string Name,
    string Level);
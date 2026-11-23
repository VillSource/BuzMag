namespace Villsource.Modules.CoreAi.Features.v1.ModelConfigs.Endpoints;

internal sealed record UpdateModelRequest(
    string Name,
    string Level,
    bool IsActive);
namespace Villsource.Modules.CoreAi.Features.v1.ModelConfigs.Endpoints;

internal sealed record UpdateProviderRequest(
    string Name,
    string? BaseUrl = null);
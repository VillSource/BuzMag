namespace Villsource.Modules.CoreAi.Contracts.v1.ModelConfigs;

public sealed record ProviderSummaryDto(
    string RefId,
    string Name,
    string? BaseUrl,
    string KeyHint,
    bool IsActive,
    int ActiveModelCount);
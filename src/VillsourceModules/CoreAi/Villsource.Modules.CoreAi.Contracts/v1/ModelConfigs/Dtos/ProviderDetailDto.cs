namespace Villsource.Modules.CoreAi.Contracts.v1.ModelConfigs;

public sealed record ProviderDetailDto(
    string RefId,
    string Name,
    string? BaseUrl,
    string KeyHint,
    bool IsActive,
    IReadOnlyList<ModelDto> Models,
    DateTimeOffset CreatedOnUtc,
    DateTimeOffset? LastModifiedOnUtc);
namespace Villsource.Modules.CoreAi.Contracts.v1.ModelConfigs;

public sealed record ModelDto(
    string RefId,
    string ProviderRefId,
    string Name,
    string Level,
    bool IsActive);
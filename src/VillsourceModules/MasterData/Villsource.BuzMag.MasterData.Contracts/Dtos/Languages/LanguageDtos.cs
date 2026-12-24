namespace Villsource.BuzMag.MasterData.Contracts.Dtos.Languages;

public sealed record LanguageDto(
    string Code,
    string? Part2BCode,
    string? Part2TCode,
    string Name,
    string InternationalName,
    string? NativeName,
    bool IsRightToLeft,
    int SortOrder,
    bool IsSystemSeeded,
    bool IsActive);

namespace Villsource.BuzMag.MasterData.Contracts.Dtos.TimeZones;

public sealed record TimeZoneDto(
    string Code,
    string? WindowsId,
    string? CountryCode,
    string Name,
    string InternationalName,
    string? StandardAbbreviation,
    string? DaylightAbbreviation,
    int BaseUtcOffsetMinutes,
    string UtcOffsetLabel,
    bool SupportsDaylightSaving,
    int SortOrder,
    bool IsSystemSeeded,
    bool IsActive);

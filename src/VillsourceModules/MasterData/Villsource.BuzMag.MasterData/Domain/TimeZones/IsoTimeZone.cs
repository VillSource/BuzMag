using System.Globalization;
using FSH.Framework.Core.Domain;
using Villsource.BuzMag.MasterData.Domain.Common;
using Villsource.Tool.UniqueKey;

namespace Villsource.BuzMag.MasterData.Domain.TimeZones;

public sealed partial class IsoTimeZone : BaseEntity<Guid>, IGlobalEntity, IAuditableEntity, ISoftDeletable
{
    private IsoTimeZone() { }

    public string ReferenceId { get; private set; } = VillsourceId.Key;
    public string Code { get; private set; } = null!;
    public string? WindowsId { get; private set; }
    public string? CountryCode { get; private set; }
    public string Name { get; private set; } = null!;
    public string InternationalName { get; private set; } = null!;
    public string? StandardAbbreviation { get; private set; }
    public string? DaylightAbbreviation { get; private set; }
    public int BaseUtcOffsetMinutes { get; private set; }
    public string UtcOffsetLabel { get; private set; } = null!;
    public bool SupportsDaylightSaving { get; private set; }
    public int SortOrder { get; private set; }
    public bool IsSystemSeeded { get; private set; }
    public bool IsActive { get; private set; } = true;

    public static IsoTimeZone Create(
        string code,
        string name,
        string internationalName,
        int baseUtcOffsetMinutes,
        bool supportsDaylightSaving = false,
        string? windowsId = null,
        string? countryCode = null,
        string? standardAbbreviation = null,
        string? daylightAbbreviation = null,
        int sortOrder = 0,
        bool isSystemSeeded = false,
        bool isActive = true)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(code);
        string normalizedCode = code.Trim();
        if (normalizedCode.Length > 64)
        {
            throw new ArgumentException("IANA time zone code must not exceed 64 characters.", nameof(code));
        }

        ArgumentException.ThrowIfNullOrWhiteSpace(name);
        ArgumentException.ThrowIfNullOrWhiteSpace(internationalName);

        if (baseUtcOffsetMinutes is < -720 or > 840)
        {
            throw new ArgumentOutOfRangeException(
                nameof(baseUtcOffsetMinutes),
                baseUtcOffsetMinutes,
                "Base UTC offset must be between -720 (UTC-12:00) and +840 (UTC+14:00) minutes.");
        }

        string? normalizedCountry = NormalizeCountryCode(countryCode);

        return new IsoTimeZone
        {
            Id = Guid.CreateVersion7(),
            ReferenceId = VillsourceId.Key,
            Code = normalizedCode,
            WindowsId = MasterDataCodeRules.NormalizeOptional(windowsId),
            CountryCode = normalizedCountry,
            Name = name.Trim(),
            InternationalName = internationalName.Trim(),
            StandardAbbreviation = MasterDataCodeRules.NormalizeOptional(standardAbbreviation),
            DaylightAbbreviation = MasterDataCodeRules.NormalizeOptional(daylightAbbreviation),
            BaseUtcOffsetMinutes = baseUtcOffsetMinutes,
            UtcOffsetLabel = FormatUtcOffset(baseUtcOffsetMinutes),
            SupportsDaylightSaving = supportsDaylightSaving,
            SortOrder = sortOrder,
            IsSystemSeeded = isSystemSeeded,
            IsActive = isActive
        };
    }

    public void Update(
        string name,
        string internationalName,
        int baseUtcOffsetMinutes,
        bool supportsDaylightSaving,
        string? windowsId,
        string? countryCode,
        string? standardAbbreviation,
        string? daylightAbbreviation,
        int sortOrder)
    {
        EnsureNotDeleted();
        ArgumentException.ThrowIfNullOrWhiteSpace(name);
        ArgumentException.ThrowIfNullOrWhiteSpace(internationalName);

        if (baseUtcOffsetMinutes is < -720 or > 840)
        {
            throw new ArgumentOutOfRangeException(
                nameof(baseUtcOffsetMinutes),
                baseUtcOffsetMinutes,
                "Base UTC offset must be between -720 (UTC-12:00) and +840 (UTC+14:00) minutes.");
        }

        Name = name.Trim();
        InternationalName = internationalName.Trim();
        BaseUtcOffsetMinutes = baseUtcOffsetMinutes;
        UtcOffsetLabel = FormatUtcOffset(baseUtcOffsetMinutes);
        SupportsDaylightSaving = supportsDaylightSaving;
        WindowsId = MasterDataCodeRules.NormalizeOptional(windowsId);
        CountryCode = NormalizeCountryCode(countryCode);
        StandardAbbreviation = MasterDataCodeRules.NormalizeOptional(standardAbbreviation);
        DaylightAbbreviation = MasterDataCodeRules.NormalizeOptional(daylightAbbreviation);
        SortOrder = sortOrder;
    }

    public void Activate()
    {
        EnsureNotDeleted();
        IsActive = true;
    }

    public void Deactivate()
    {
        EnsureNotDeleted();
        IsActive = false;
    }

    public void Delete(string? deletedBy = null)
    {
        if (IsDeleted) return;
        if (IsSystemSeeded)
        {
            throw new InvalidOperationException($"System-seeded time zone '{Code}' cannot be deleted. Deactivate it instead.");
        }

        IsDeleted = true;
        IsActive = false;
        DeletedOnUtc = DateTimeOffset.UtcNow;
        DeletedBy = deletedBy;
    }

    public static string FormatUtcOffset(int totalMinutes)
    {
        string sign = totalMinutes < 0 ? "-" : "+";
        int abs = Math.Abs(totalMinutes);
        int hours = abs / 60;
        int minutes = abs % 60;
        return string.Create(CultureInfo.InvariantCulture, $"UTC{sign}{hours:D2}:{minutes:D2}");
    }

    private static string? NormalizeCountryCode(string? countryCode)
    {
        string? normalized = MasterDataCodeRules.NormalizeOptionalUpper(countryCode);
        if (normalized is not null && normalized.Length != 2)
        {
            throw new ArgumentException("Country code must be a 2-letter ISO 3166-1 Alpha-2 code.", nameof(countryCode));
        }

        return normalized;
    }

    private void EnsureNotDeleted()
    {
        if (IsDeleted)
        {
            throw new InvalidOperationException($"Time zone '{Code}' has already been deleted.");
        }
    }
}

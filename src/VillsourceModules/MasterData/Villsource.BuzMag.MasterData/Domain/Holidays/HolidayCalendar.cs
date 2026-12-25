using FSH.Framework.Core.Domain;
using Villsource.BuzMag.MasterData.Domain.Common;
using Villsource.Tool.UniqueKey;

namespace Villsource.BuzMag.MasterData.Domain.Holidays;

public sealed partial class HolidayCalendar : BaseEntity<Guid>, IAuditableEntity, ISoftDeletable
{
    private readonly List<HolidayEntry> _entries = [];

    private HolidayCalendar() { }

    public string ReferenceId { get; private set; } = VillsourceId.Key;
    public string Code { get; private set; } = default!;
    public string Name { get; private set; } = default!;
    public string InternationalName { get; private set; } = default!;
    public string CountryCode { get; private set; } = default!;
    public string? Description { get; private set; }
    public bool IsSystemTemplate { get; private set; }
    public bool IsActive { get; private set; } = true;

    public IReadOnlyCollection<HolidayEntry> Entries => _entries.AsReadOnly();

    public static HolidayCalendar Create(
        string code,
        string name,
        string internationalName,
        string countryCode,
        string? description = null,
        bool isSystemTemplate = false,
        bool isActive = true)
    {
        var normalizedCode = MasterDataCodeRules.NormalizeCode(code, nameof(code), 40);
        var normalizedName = ValidateRequiredText(name, nameof(name), 200);
        var normalizedInternationalName = ValidateRequiredText(internationalName, nameof(internationalName), 200);
        var normalizedCountryCode = NormalizeCountryCode(countryCode);
        var normalizedDescription = ValidateOptionalText(description, nameof(description), 500);

        return new HolidayCalendar
        {
            Id = Guid.CreateVersion7(),
            ReferenceId = VillsourceId.Key,
            Code = normalizedCode,
            Name = normalizedName,
            InternationalName = normalizedInternationalName,
            CountryCode = normalizedCountryCode,
            Description = normalizedDescription,
            IsSystemTemplate = isSystemTemplate,
            IsActive = isActive
        };
    }

    public void Update(
        string name,
        string internationalName,
        string countryCode,
        string? description = null)
    {
        EnsureNotDeleted();

        Name = ValidateRequiredText(name, nameof(name), 200);
        InternationalName = ValidateRequiredText(internationalName, nameof(internationalName), 200);
        CountryCode = NormalizeCountryCode(countryCode);
        Description = ValidateOptionalText(description, nameof(description), 500);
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
        if (IsDeleted)
        {
            return;
        }

        if (IsSystemTemplate)
        {
            throw new InvalidOperationException($"System template holiday calendar '{Code}' cannot be deleted. Deactivate it instead.");
        }

        IsDeleted = true;
        IsActive = false;
        DeletedOnUtc = DateTimeOffset.UtcNow;
        DeletedBy = deletedBy;
    }

    private static string NormalizeCountryCode(string countryCode)
    {
        if (string.IsNullOrWhiteSpace(countryCode))
        {
            throw new ArgumentException("Country code cannot be null or whitespace.", nameof(countryCode));
        }

        var normalized = countryCode.Trim().ToUpperInvariant();
        if (normalized.Length != 2 || !char.IsAsciiLetterUpper(normalized[0]) || !char.IsAsciiLetterUpper(normalized[1]))
        {
            throw new ArgumentException($"Country code '{countryCode}' must be a 2-letter ISO 3166-1 alpha-2 code.", nameof(countryCode));
        }

        return normalized;
    }

    private static string ValidateRequiredText(string value, string paramName, int maxLength)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            throw new ArgumentException("Value cannot be null or whitespace.", paramName);
        }
        var trimmed = value.Trim();
        if (trimmed.Length > maxLength)
        {
            throw new ArgumentException($"Value exceeds maximum length of {maxLength}.", paramName);
        }

        return trimmed;
    }

    private static string? ValidateOptionalText(string? value, string paramName, int maxLength)
    {
        var trimmed = MasterDataCodeRules.NormalizeOptional(value);
        if (trimmed is not null && trimmed.Length > maxLength)
        {
            throw new ArgumentException($"Value exceeds maximum length of {maxLength}.", paramName);
        }

        return trimmed;
    }

    private void EnsureNotDeleted()
    {
        if (IsDeleted)
        {
            throw new InvalidOperationException($"HolidayCalendar '{ReferenceId}' has already been deleted.");
        }
    }
}

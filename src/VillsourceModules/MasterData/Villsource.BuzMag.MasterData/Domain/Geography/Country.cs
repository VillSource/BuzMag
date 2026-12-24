using FSH.Framework.Core.Domain;
using Villsource.BuzMag.MasterData.Domain.Common;
using Villsource.Tool.UniqueKey;

namespace Villsource.BuzMag.MasterData.Domain.Geography;

public sealed partial class Country : BaseEntity<Guid>, IGlobalEntity, IAuditableEntity, ISoftDeletable
{
    private readonly List<Region> _regions = [];

    private Country() { }

    public string ReferenceId { get; private set; } = VillsourceId.Key;
    public string Alpha2Code { get; private set; } = null!;
    public string Alpha3Code { get; private set; } = null!;
    public string? NumericCode { get; private set; }
    public string Name { get; private set; } = null!;
    public string InternationalName { get; private set; } = null!;
    public string? PhoneDialCode { get; private set; }
    public string? DefaultCurrencyCode { get; private set; }
    public string? PostalCodeRegex { get; private set; }
    public string? AddressFormatTemplate { get; private set; }
    public int SortOrder { get; private set; }
    public bool IsSystemSeeded { get; private set; }
    public bool IsActive { get; private set; } = true;
    public IReadOnlyCollection<Region> Regions => _regions.AsReadOnly();

    public static Country Create(
        string alpha2Code,
        string alpha3Code,
        string name,
        string internationalName,
        string? numericCode = null,
        string? phoneDialCode = null,
        string? defaultCurrencyCode = null,
        string? postalCodeRegex = null,
        string? addressFormatTemplate = null,
        int sortOrder = 0,
        bool isSystemSeeded = false,
        bool isActive = true)
    {
        var a2 = MasterDataCodeRules.NormalizeCode(alpha2Code, nameof(alpha2Code), 2);
        if (a2.Length != 2) throw new ArgumentException("Alpha2Code must be exactly 2 characters.", nameof(alpha2Code));

        var a3 = MasterDataCodeRules.NormalizeCode(alpha3Code, nameof(alpha3Code), 3);
        if (a3.Length != 3) throw new ArgumentException("Alpha3Code must be exactly 3 characters.", nameof(alpha3Code));

        ArgumentException.ThrowIfNullOrWhiteSpace(name);
        ArgumentException.ThrowIfNullOrWhiteSpace(internationalName);

        return new Country
        {
            Id = Guid.CreateVersion7(),
            ReferenceId = VillsourceId.Key,
            Alpha2Code = a2,
            Alpha3Code = a3,
            NumericCode = MasterDataCodeRules.NormalizeOptional(numericCode),
            Name = name.Trim(),
            InternationalName = internationalName.Trim(),
            PhoneDialCode = MasterDataCodeRules.NormalizeOptional(phoneDialCode),
            DefaultCurrencyCode = MasterDataCodeRules.NormalizeOptionalUpper(defaultCurrencyCode),
            PostalCodeRegex = MasterDataCodeRules.NormalizeOptional(postalCodeRegex),
            AddressFormatTemplate = MasterDataCodeRules.NormalizeOptional(addressFormatTemplate),
            SortOrder = sortOrder,
            IsSystemSeeded = isSystemSeeded,
            IsActive = isActive
        };
    }

    public void Update(
        string name,
        string internationalName,
        string? numericCode,
        string? phoneDialCode,
        string? defaultCurrencyCode,
        string? postalCodeRegex,
        string? addressFormatTemplate,
        int sortOrder)
    {
        EnsureNotDeleted();
        ArgumentException.ThrowIfNullOrWhiteSpace(name);
        ArgumentException.ThrowIfNullOrWhiteSpace(internationalName);

        Name = name.Trim();
        InternationalName = internationalName.Trim();
        NumericCode = MasterDataCodeRules.NormalizeOptional(numericCode);
        PhoneDialCode = MasterDataCodeRules.NormalizeOptional(phoneDialCode);
        DefaultCurrencyCode = MasterDataCodeRules.NormalizeOptionalUpper(defaultCurrencyCode);
        PostalCodeRegex = MasterDataCodeRules.NormalizeOptional(postalCodeRegex);
        AddressFormatTemplate = MasterDataCodeRules.NormalizeOptional(addressFormatTemplate);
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
            throw new InvalidOperationException($"System-seeded country '{Alpha2Code}' cannot be deleted. Deactivate it instead.");
        }

        if (_regions.Any(r => !r.IsDeleted))
        {
            throw new InvalidOperationException("Cannot delete a country while regions still exist.");
        }

        IsDeleted = true;
        IsActive = false;
        DeletedOnUtc = DateTimeOffset.UtcNow;
        DeletedBy = deletedBy;
    }

    private void EnsureNotDeleted()
    {
        if (IsDeleted)
        {
            throw new InvalidOperationException($"Country '{ReferenceId}' has already been deleted.");
        }
    }
}

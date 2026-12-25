using FSH.Framework.Core.Domain;
using Villsource.BuzMag.MasterData.Contracts.Constants;
using Villsource.BuzMag.MasterData.Domain.Common;
using Villsource.Tool.UniqueKey;

namespace Villsource.BuzMag.MasterData.Domain.Geography;

public sealed partial class Region : BaseEntity<Guid>, IGlobalEntity, IAuditableEntity, ISoftDeletable
{
    private readonly List<Region> _children = [];

    private Region() { }

    public string ReferenceId { get; private set; } = VillsourceId.Key;
    public Guid CountryId { get; private set; }
    public Country? Country { get; }
    public Guid? ParentRegionId { get; private set; }
    public Region? ParentRegion { get; }
    public IReadOnlyCollection<Region> Children => _children.AsReadOnly();
    public string Code { get; private set; } = null!;
    public string Name { get; private set; } = null!;
    public string InternationalName { get; private set; } = null!;
    public RegionType RegionType { get; private set; } = RegionType.Province;
    public string? PostalCodePrefix { get; private set; }
    public int SortOrder { get; private set; }
    public bool IsSystemSeeded { get; private set; }
    public bool IsActive { get; private set; } = true;

    public static Region Create(
        Guid countryId,
        string code,
        string name,
        string internationalName,
        RegionType? regionType = null,
        Guid? parentRegionId = null,
        string? postalCodePrefix = null,
        int sortOrder = 0,
        bool isSystemSeeded = false,
        bool isActive = true)
    {
        if (countryId == Guid.Empty) throw new ArgumentException("CountryId cannot be empty.", nameof(countryId));
        var normalizedCode = MasterDataCodeRules.NormalizeCode(code, nameof(code), 30);
        ArgumentException.ThrowIfNullOrWhiteSpace(name);
        ArgumentException.ThrowIfNullOrWhiteSpace(internationalName);

        return new Region
        {
            Id = Guid.CreateVersion7(),
            ReferenceId = VillsourceId.Key,
            CountryId = countryId,
            ParentRegionId = parentRegionId,
            Code = normalizedCode,
            Name = name.Trim(),
            InternationalName = internationalName.Trim(),
            RegionType = regionType ?? RegionType.Province,
            PostalCodePrefix = MasterDataCodeRules.NormalizeOptional(postalCodePrefix),
            SortOrder = sortOrder,
            IsSystemSeeded = isSystemSeeded,
            IsActive = isActive
        };
    }

    public void Update(
        string name,
        string internationalName,
        RegionType regionType,
        Guid? parentRegionId,
        string? postalCodePrefix,
        int sortOrder)
    {
        EnsureNotDeleted();
        ArgumentException.ThrowIfNullOrWhiteSpace(name);
        ArgumentException.ThrowIfNullOrWhiteSpace(internationalName);
        ArgumentNullException.ThrowIfNull(regionType);

        if (parentRegionId.HasValue && parentRegionId.Value == Id)
        {
            throw new InvalidOperationException("A region cannot be its own parent.");
        }

        Name = name.Trim();
        InternationalName = internationalName.Trim();
        RegionType = regionType;
        ParentRegionId = parentRegionId;
        PostalCodePrefix = MasterDataCodeRules.NormalizeOptional(postalCodePrefix);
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
            throw new InvalidOperationException($"System-seeded region '{Code}' cannot be deleted. Deactivate it instead.");
        }

        if (_children.Any(c => !c.IsDeleted))
        {
            throw new InvalidOperationException("Cannot delete a region while child regions still exist.");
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
            throw new InvalidOperationException($"Region '{ReferenceId}' has already been deleted.");
        }
    }
}

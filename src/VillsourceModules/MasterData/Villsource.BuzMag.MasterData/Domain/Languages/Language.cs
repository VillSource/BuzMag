using FSH.Framework.Core.Domain;
using Villsource.BuzMag.MasterData.Domain.Common;
using Villsource.Tool.UniqueKey;

namespace Villsource.BuzMag.MasterData.Domain.Languages;

public sealed partial class Language : BaseEntity<Guid>, IGlobalEntity, IAuditableEntity, ISoftDeletable
{
    private Language() { }

    public string ReferenceId { get; private set; } = VillsourceId.Key;
    public string Code { get; private set; } = null!;
    public string? Part2BCode { get; private set; }
    public string? Part2TCode { get; private set; }
    public string Name { get; private set; } = null!;
    public string InternationalName { get; private set; } = null!;
    public string? NativeName { get; private set; }
    public bool IsRightToLeft { get; private set; }
    public int SortOrder { get; private set; }
    public bool IsSystemSeeded { get; private set; }
    public bool IsActive { get; private set; } = true;

    public static Language Create(
        string code,
        string name,
        string internationalName,
        string? part2BCode = null,
        string? part2TCode = null,
        string? nativeName = null,
        bool isRightToLeft = false,
        int sortOrder = 0,
        bool isSystemSeeded = false,
        bool isActive = true)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(code);
        string normalizedCode = NormalizeIsoCode(code);
        if (normalizedCode.Length is < 2 or > 10)
        {
            throw new ArgumentException("Language code must be between 2 and 10 characters (ISO 639-1 / BCP-47).", nameof(code));
        }

        ArgumentException.ThrowIfNullOrWhiteSpace(name);
        ArgumentException.ThrowIfNullOrWhiteSpace(internationalName);

        return new Language
        {
            Id = Guid.CreateVersion7(),
            ReferenceId = VillsourceId.Key,
            Code = normalizedCode,
            Part2BCode = MasterDataCodeRules.NormalizeOptionalUpper(part2BCode),
            Part2TCode = MasterDataCodeRules.NormalizeOptionalUpper(part2TCode),
            Name = name.Trim(),
            InternationalName = internationalName.Trim(),
            NativeName = MasterDataCodeRules.NormalizeOptional(nativeName),
            IsRightToLeft = isRightToLeft,
            SortOrder = sortOrder,
            IsSystemSeeded = isSystemSeeded,
            IsActive = isActive
        };
    }

    public void Update(
        string name,
        string internationalName,
        string? part2BCode,
        string? part2TCode,
        string? nativeName,
        bool isRightToLeft,
        int sortOrder)
    {
        EnsureNotDeleted();
        ArgumentException.ThrowIfNullOrWhiteSpace(name);
        ArgumentException.ThrowIfNullOrWhiteSpace(internationalName);

        Name = name.Trim();
        InternationalName = internationalName.Trim();
        Part2BCode = MasterDataCodeRules.NormalizeOptionalUpper(part2BCode);
        Part2TCode = MasterDataCodeRules.NormalizeOptionalUpper(part2TCode);
        NativeName = MasterDataCodeRules.NormalizeOptional(nativeName);
        IsRightToLeft = isRightToLeft;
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
            throw new InvalidOperationException($"System-seeded language '{Code}' cannot be deleted. Deactivate it instead.");
        }

        IsDeleted = true;
        IsActive = false;
        DeletedOnUtc = DateTimeOffset.UtcNow;
        DeletedBy = deletedBy;
    }

    internal static string NormalizeIsoCode(string value) => value.Trim().ToUpperInvariant();

    private void EnsureNotDeleted()
    {
        if (IsDeleted)
        {
            throw new InvalidOperationException($"Language '{Code}' has already been deleted.");
        }
    }
}

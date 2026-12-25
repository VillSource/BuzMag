using Villsource.BuzMag.MasterData.Contracts.Constants;
using FSH.Framework.Core.Domain;
using Villsource.Tool.UniqueKey;

namespace Villsource.BuzMag.People.Domain.Persons;

public sealed partial class PersonIdentification : BaseEntity<Guid>, IAuditableEntity, ISoftDeletable
{
    private PersonIdentification() { }

    public string ReferenceId { get; } = VillsourceId.Key;
    public Guid PersonId { get; private set; }
    public string IdentificationType { get; private set; } = default!;
    public string IssuingCountryCode { get; private set; } = default!;
    public string DocumentNumber { get; private set; } = default!;
    public DateOnly? IssuedDate { get; private set; }
    public DateOnly? ExpiryDate { get; private set; }
    public bool IsPrimary { get; private set; }
    public string? AttachmentFileRefId { get; private set; }

    internal static PersonIdentification Create(
        Guid personId,
        string identificationType,
        string issuingCountryCode,
        string documentNumber,
        DateOnly? issuedDate,
        DateOnly? expiryDate,
        bool isPrimary,
        string? attachmentFileRefId)
    {
        var resolvedType = MasterData.Contracts.Constants.IdentificationType.FromKey(identificationType);
        var normalizedCountry = PersonRules.NormalizeAndValidateCountryCode(issuingCountryCode, nameof(issuingCountryCode));
        var normalizedDocNo = PersonRules.NormalizeRequiredText(documentNumber, nameof(documentNumber), PersonRules.MaxDocumentNumberLength);

        if (issuedDate.HasValue && expiryDate.HasValue && expiryDate.Value < issuedDate.Value)
        {
            throw new ArgumentException("ExpiryDate cannot be earlier than IssuedDate.", nameof(expiryDate));
        }

        return new PersonIdentification
        {
            Id = Guid.CreateVersion7(),
            PersonId = personId,
            IdentificationType = resolvedType.Key,
            IssuingCountryCode = normalizedCountry,
            DocumentNumber = normalizedDocNo,
            IssuedDate = issuedDate,
            ExpiryDate = expiryDate,
            IsPrimary = isPrimary,
            AttachmentFileRefId = PersonRules.NormalizeOptionalText(attachmentFileRefId, PersonRules.MaxFileRefLength, nameof(attachmentFileRefId))
        };
    }

    internal void Update(
        string identificationType,
        string issuingCountryCode,
        string documentNumber,
        DateOnly? issuedDate,
        DateOnly? expiryDate,
        bool isPrimary,
        string? attachmentFileRefId)
    {
        var resolvedType = MasterData.Contracts.Constants.IdentificationType.FromKey(identificationType);
        var normalizedCountry = PersonRules.NormalizeAndValidateCountryCode(issuingCountryCode, nameof(issuingCountryCode));
        var normalizedDocNo = PersonRules.NormalizeRequiredText(documentNumber, nameof(documentNumber), PersonRules.MaxDocumentNumberLength);

        if (issuedDate.HasValue && expiryDate.HasValue && expiryDate.Value < issuedDate.Value)
        {
            throw new ArgumentException("ExpiryDate cannot be earlier than IssuedDate.", nameof(expiryDate));
        }

        IdentificationType = resolvedType.Key;
        IssuingCountryCode = normalizedCountry;
        DocumentNumber = normalizedDocNo;
        IssuedDate = issuedDate;
        ExpiryDate = expiryDate;
        IsPrimary = isPrimary;
        AttachmentFileRefId = PersonRules.NormalizeOptionalText(attachmentFileRefId, PersonRules.MaxFileRefLength, nameof(attachmentFileRefId));
    }

    internal void SetPrimary(bool isPrimary) => IsPrimary = isPrimary;

    internal void Delete(string? deletedBy, DateTimeOffset deletedOnUtc)
    {
        if (IsDeleted) return;
        IsDeleted = true;
        IsPrimary = false;
        DeletedBy = deletedBy;
        DeletedOnUtc = deletedOnUtc;
    }
}

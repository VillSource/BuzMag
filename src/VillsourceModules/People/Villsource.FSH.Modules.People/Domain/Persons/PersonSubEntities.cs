using FSH.Framework.Core.Domain;
using Villsource.FSH.Modules.People.Contracts.Constants;
using Villsource.Tool.UniqueKey;

namespace Villsource.FSH.Modules.People.Domain.Persons;

public sealed partial class PersonNameHistory : BaseEntity<Guid>, IAuditableEntity, ISoftDeletable
{
    private PersonNameHistory() { }

    public string ReferenceId { get; } = VillsourceId.Key;
    public Guid PersonId { get; private set; }
    public string Title { get; private set; } = default!;
    public string FirstName { get; private set; } = default!;
    public string? MiddleName { get; private set; }
    public string LastName { get; private set; } = default!;
    public string InternationalTitle { get; private set; } = default!;
    public string InternationalFirstName { get; private set; } = default!;
    public string? InternationalMiddleName { get; private set; }
    public string InternationalLastName { get; private set; } = default!;
    public DateTimeOffset EffectiveFrom { get; private set; }
    public DateTimeOffset? EffectiveTo { get; private set; }
    public string? ChangeReason { get; private set; }
    public Guid? SourceTransactionId { get; private set; }

    public string FullName => PersonRules.FormatFullName(Title, FirstName, MiddleName, LastName);
    public string InternationalFullName => PersonRules.FormatFullName(InternationalTitle, InternationalFirstName, InternationalMiddleName, InternationalLastName);

    internal static PersonNameHistory Create(
        Guid personId,
        string title,
        string firstName,
        string? middleName,
        string lastName,
        string internationalTitle,
        string internationalFirstName,
        string? internationalMiddleName,
        string internationalLastName,
        DateTimeOffset effectiveFromUtc,
        DateTimeOffset? effectiveToUtc = null,
        string? changeReason = null,
        Guid? sourceTransactionId = null)
    {
        var from = effectiveFromUtc.ToUniversalTime();
        var to = effectiveToUtc?.ToUniversalTime();
        if (to.HasValue && to.Value <= from)
        {
            throw new ArgumentException("EffectiveTo must be strictly after EffectiveFrom for name history slices.", nameof(effectiveToUtc));
        }

        return new PersonNameHistory
        {
            Id = Guid.CreateVersion7(),
            PersonId = personId,
            Title = title,
            FirstName = firstName,
            MiddleName = middleName,
            LastName = lastName,
            InternationalTitle = internationalTitle,
            InternationalFirstName = internationalFirstName,
            InternationalMiddleName = internationalMiddleName,
            InternationalLastName = internationalLastName,
            EffectiveFrom = from,
            EffectiveTo = to,
            ChangeReason = PersonRules.NormalizeOptionalText(changeReason, PersonRules.MaxReasonLength, nameof(changeReason)),
            SourceTransactionId = sourceTransactionId
        };
    }

    internal void CloseAt(DateTimeOffset effectiveToUtc)
    {
        var utc = effectiveToUtc.ToUniversalTime();
        if (utc <= EffectiveFrom)
        {
            throw new InvalidOperationException("Cannot close a name history slice at or before its EffectiveFrom timestamp.");
        }

        EffectiveTo = utc;
    }

    internal void AttachTransaction(Guid transactionId) => SourceTransactionId = transactionId;

    internal void Delete(string? deletedBy, DateTimeOffset deletedOnUtc)
    {
        if (IsDeleted) return;
        IsDeleted = true;
        DeletedBy = deletedBy;
        DeletedOnUtc = deletedOnUtc;
    }

    public bool IsEffectiveAt(DateTimeOffset asOfUtc)
    {
        var utc = asOfUtc.ToUniversalTime();
        return !IsDeleted && EffectiveFrom <= utc && (!EffectiveTo.HasValue || EffectiveTo.Value > utc);
    }
}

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
        var resolvedType = Contracts.Constants.IdentificationType.FromKey(identificationType);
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
        var resolvedType = Contracts.Constants.IdentificationType.FromKey(identificationType);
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

public sealed partial class EmergencyContact : BaseEntity<Guid>, IAuditableEntity, ISoftDeletable
{
    private EmergencyContact() { }

    public string ReferenceId { get; } = VillsourceId.Key;
    public Guid PersonId { get; private set; }
    public string ContactName { get; private set; } = default!;
    public string Relationship { get; private set; } = default!;
    public string PrimaryPhone { get; private set; } = default!;
    public string? SecondaryPhone { get; private set; }
    public int PriorityOrder { get; private set; } = 1;

    internal static EmergencyContact Create(
        Guid personId,
        string contactName,
        string relationship,
        string primaryPhone,
        string? secondaryPhone,
        int priorityOrder)
    {
        if (priorityOrder < 1)
        {
            throw new ArgumentOutOfRangeException(nameof(priorityOrder), "PriorityOrder must be at least 1.");
        }

        return new EmergencyContact
        {
            Id = Guid.CreateVersion7(),
            PersonId = personId,
            ContactName = PersonRules.NormalizeRequiredText(contactName, nameof(contactName), PersonRules.MaxNameLength),
            Relationship = PersonRules.NormalizeRequiredText(relationship, nameof(relationship), PersonRules.MaxRelationshipLength),
            PrimaryPhone = PersonRules.NormalizeRequiredText(primaryPhone, nameof(primaryPhone), PersonRules.MaxPhoneLength),
            SecondaryPhone = PersonRules.NormalizeOptionalText(secondaryPhone, PersonRules.MaxPhoneLength, nameof(secondaryPhone)),
            PriorityOrder = priorityOrder
        };
    }

    internal void Update(
        string contactName,
        string relationship,
        string primaryPhone,
        string? secondaryPhone,
        int priorityOrder)
    {
        if (priorityOrder < 1)
        {
            throw new ArgumentOutOfRangeException(nameof(priorityOrder), "PriorityOrder must be at least 1.");
        }

        ContactName = PersonRules.NormalizeRequiredText(contactName, nameof(contactName), PersonRules.MaxNameLength);
        Relationship = PersonRules.NormalizeRequiredText(relationship, nameof(relationship), PersonRules.MaxRelationshipLength);
        PrimaryPhone = PersonRules.NormalizeRequiredText(primaryPhone, nameof(primaryPhone), PersonRules.MaxPhoneLength);
        SecondaryPhone = PersonRules.NormalizeOptionalText(secondaryPhone, PersonRules.MaxPhoneLength, nameof(secondaryPhone));
        PriorityOrder = priorityOrder;
    }

    internal void Delete(string? deletedBy, DateTimeOffset deletedOnUtc)
    {
        if (IsDeleted) return;
        IsDeleted = true;
        DeletedBy = deletedBy;
        DeletedOnUtc = deletedOnUtc;
    }
}

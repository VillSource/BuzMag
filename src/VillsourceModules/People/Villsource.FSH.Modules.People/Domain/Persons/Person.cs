using FSH.Framework.Core.Domain;
using Villsource.FSH.Modules.People.Contracts.Constants;
using Villsource.FSH.Modules.People.Domain.Persons.Events;
using Villsource.ObjectValue;
using Villsource.Tool.UniqueKey;

namespace Villsource.FSH.Modules.People.Domain.Persons;

public sealed partial class Person : AggregateRoot<Guid>, IAuditableEntity, ISoftDeletable
{
    private readonly List<PersonNameHistory> _nameHistory = [];
    private readonly List<PersonIdentification> _identifications = [];
    private readonly List<EmergencyContact> _emergencyContacts = [];

    private Person() { }

    public string ReferenceId { get; } = VillsourceId.Key;
    public string? UserId { get; private set; }

    // Current Legal Name (denormalized from latest effective <= now slice)
    public string Title { get; private set; } = default!;
    public string FirstName { get; private set; } = default!;
    public string? MiddleName { get; private set; }
    public string LastName { get; private set; } = default!;
    public string InternationalTitle { get; private set; } = default!;
    public string InternationalFirstName { get; private set; } = default!;
    public string? InternationalMiddleName { get; private set; }
    public string InternationalLastName { get; private set; } = default!;
    public string? Nickname { get; private set; }

    // Directory & Sensitive Contact
    public string PrimaryWorkEmail { get; private set; } = default!;
    public string? PersonalEmail { get; private set; }
    public string? WorkPhone { get; private set; }
    public string? MobilePhone { get; private set; }
    public string? AvatarFileRefId { get; private set; }
    public Address CurrentAddress { get; private set; } = Address.Empty();

    // Sensitive Demographics
    public DateOnly? DateOfBirth { get; private set; }
    public string Gender { get; private set; } = Contracts.Constants.Gender.Unspecified.Key;
    public string? NationalityCode { get; private set; }

    public bool IsActive { get; private set; } = true;

    public string FullName => PersonRules.FormatFullName(Title, FirstName, MiddleName, LastName);
    public string InternationalFullName => PersonRules.FormatFullName(InternationalTitle, InternationalFirstName, InternationalMiddleName, InternationalLastName);

    public IReadOnlyCollection<PersonNameHistory> NameHistory => _nameHistory.AsReadOnly();
    public IReadOnlyCollection<PersonIdentification> Identifications => _identifications.AsReadOnly();
    public IReadOnlyCollection<EmergencyContact> EmergencyContacts => _emergencyContacts.AsReadOnly();

    public static Person Create(
        string title,
        string firstName,
        string lastName,
        string internationalTitle,
        string internationalFirstName,
        string internationalLastName,
        string primaryWorkEmail,
        string? middleName = null,
        string? internationalMiddleName = null,
        string? nickname = null,
        string? userId = null,
        string? personalEmail = null,
        string? workPhone = null,
        string? mobilePhone = null,
        string? avatarFileRefId = null,
        Address? currentAddress = null,
        DateOnly? dateOfBirth = null,
        string? gender = null,
        string? nationalityCode = null,
        DateTimeOffset? effectiveFromUtc = null)
    {
        var normTitle = PersonRules.NormalizeRequiredText(title, nameof(title), PersonRules.MaxTitleLength);
        var normFirst = PersonRules.NormalizeRequiredText(firstName, nameof(firstName), PersonRules.MaxNameLength);
        var normMiddle = PersonRules.NormalizeOptionalText(middleName, PersonRules.MaxNameLength, nameof(middleName));
        var normLast = PersonRules.NormalizeRequiredText(lastName, nameof(lastName), PersonRules.MaxNameLength);

        var normIntlTitle = PersonRules.NormalizeRequiredText(internationalTitle, nameof(internationalTitle), PersonRules.MaxTitleLength);
        var normIntlFirst = PersonRules.NormalizeRequiredText(internationalFirstName, nameof(internationalFirstName), PersonRules.MaxNameLength);
        var normIntlMiddle = PersonRules.NormalizeOptionalText(internationalMiddleName, PersonRules.MaxNameLength, nameof(internationalMiddleName));
        var normIntlLast = PersonRules.NormalizeRequiredText(internationalLastName, nameof(internationalLastName), PersonRules.MaxNameLength);

        var normWorkEmail = PersonRules.NormalizeAndValidateEmail(primaryWorkEmail, nameof(primaryWorkEmail));
        var normPersonalEmail = PersonRules.NormalizeOptionalEmail(personalEmail, nameof(personalEmail));
        var resolvedGender = string.IsNullOrWhiteSpace(gender)
            ? Contracts.Constants.Gender.Unspecified
            : Contracts.Constants.Gender.FromKey(gender);
        var normNationality = PersonRules.NormalizeOptionalCountryCode(nationalityCode, nameof(nationalityCode));
        var normUserId = PersonRules.NormalizeOptionalText(userId, PersonRules.MaxUserIdLength, nameof(userId));

        var initialEffectiveFrom = (effectiveFromUtc ?? DateTimeOffset.UtcNow).ToUniversalTime();

        var person = new Person
        {
            Id = Guid.CreateVersion7(),
            UserId = normUserId,
            Title = normTitle,
            FirstName = normFirst,
            MiddleName = normMiddle,
            LastName = normLast,
            InternationalTitle = normIntlTitle,
            InternationalFirstName = normIntlFirst,
            InternationalMiddleName = normIntlMiddle,
            InternationalLastName = normIntlLast,
            Nickname = PersonRules.NormalizeOptionalText(nickname, PersonRules.MaxNicknameLength, nameof(nickname)),
            PrimaryWorkEmail = normWorkEmail,
            PersonalEmail = normPersonalEmail,
            WorkPhone = PersonRules.NormalizeOptionalText(workPhone, PersonRules.MaxPhoneLength, nameof(workPhone)),
            MobilePhone = PersonRules.NormalizeOptionalText(mobilePhone, PersonRules.MaxPhoneLength, nameof(mobilePhone)),
            AvatarFileRefId = PersonRules.NormalizeOptionalText(avatarFileRefId, PersonRules.MaxFileRefLength, nameof(avatarFileRefId)),
            CurrentAddress = currentAddress ?? Address.Empty(),
            DateOfBirth = dateOfBirth,
            Gender = resolvedGender.Key,
            NationalityCode = normNationality,
            IsActive = true
        };

        var initialNameSlice = PersonNameHistory.Create(
            personId: person.Id,
            title: normTitle,
            firstName: normFirst,
            middleName: normMiddle,
            lastName: normLast,
            internationalTitle: normIntlTitle,
            internationalFirstName: normIntlFirst,
            internationalMiddleName: normIntlMiddle,
            internationalLastName: normIntlLast,
            effectiveFromUtc: initialEffectiveFrom,
            changeReason: "Initial person creation");

        person._nameHistory.Add(initialNameSlice);

        person.AddDomainEvent(DomainEvent.Create((eventId, ts) =>
            new PersonCreatedDomainEvent(
                PersonId: person.Id,
                PersonRefId: person.ReferenceId,
                FullName: person.FullName,
                InternationalFullName: person.InternationalFullName,
                PrimaryWorkEmail: person.PrimaryWorkEmail,
                UserId: person.UserId,
                EventId: eventId,
                OccurredOnUtc: ts)));

        return person;
    }

    public bool UpdateContactProfile(
        string primaryWorkEmail,
        string? nickname,
        string? workPhone,
        string? avatarFileRefId)
    {
        EnsureNotDeleted();

        var normWorkEmail = PersonRules.NormalizeAndValidateEmail(primaryWorkEmail, nameof(primaryWorkEmail));
        var normNickname = PersonRules.NormalizeOptionalText(nickname, PersonRules.MaxNicknameLength, nameof(nickname));
        var normWorkPhone = PersonRules.NormalizeOptionalText(workPhone, PersonRules.MaxPhoneLength, nameof(workPhone));
        var normAvatar = PersonRules.NormalizeOptionalText(avatarFileRefId, PersonRules.MaxFileRefLength, nameof(avatarFileRefId));

        if (string.Equals(PrimaryWorkEmail, normWorkEmail, StringComparison.Ordinal) &&
            string.Equals(Nickname, normNickname, StringComparison.Ordinal) &&
            string.Equals(WorkPhone, normWorkPhone, StringComparison.Ordinal) &&
            string.Equals(AvatarFileRefId, normAvatar, StringComparison.Ordinal))
        {
            return false;
        }

        PrimaryWorkEmail = normWorkEmail;
        Nickname = normNickname;
        WorkPhone = normWorkPhone;
        AvatarFileRefId = normAvatar;

        RaisePersonUpdatedEvent();
        return true;
    }

    public PersonNameHistory ChangeLegalName(
        string title,
        string firstName,
        string? middleName,
        string lastName,
        string internationalTitle,
        string internationalFirstName,
        string? internationalMiddleName,
        string internationalLastName,
        DateTimeOffset effectiveFromUtc,
        string? reason = null,
        DateTimeOffset? currentClockUtc = null)
    {
        EnsureNotDeleted();

        var normTitle = PersonRules.NormalizeRequiredText(title, nameof(title), PersonRules.MaxTitleLength);
        var normFirst = PersonRules.NormalizeRequiredText(firstName, nameof(firstName), PersonRules.MaxNameLength);
        var normMiddle = PersonRules.NormalizeOptionalText(middleName, PersonRules.MaxNameLength, nameof(middleName));
        var normLast = PersonRules.NormalizeRequiredText(lastName, nameof(lastName), PersonRules.MaxNameLength);

        var normIntlTitle = PersonRules.NormalizeRequiredText(internationalTitle, nameof(internationalTitle), PersonRules.MaxTitleLength);
        var normIntlFirst = PersonRules.NormalizeRequiredText(internationalFirstName, nameof(internationalFirstName), PersonRules.MaxNameLength);
        var normIntlMiddle = PersonRules.NormalizeOptionalText(internationalMiddleName, PersonRules.MaxNameLength, nameof(internationalMiddleName));
        var normIntlLast = PersonRules.NormalizeRequiredText(internationalLastName, nameof(internationalLastName), PersonRules.MaxNameLength);

        var utcFrom = effectiveFromUtc.ToUniversalTime();
        var activeSlices = _nameHistory
            .Where(s => !s.IsDeleted)
            .OrderBy(s => s.EffectiveFrom)
            .ToList();

        if (activeSlices.Any(s => s.EffectiveFrom == utcFrom))
        {
            throw new InvalidOperationException($"A legal name change already exists at exact effective timestamp '{utcFrom:O}'.");
        }

        var nextSlice = activeSlices.FirstOrDefault(s => s.EffectiveFrom > utcFrom);
        var containingSlice = activeSlices.LastOrDefault(s =>
            s.EffectiveFrom < utcFrom && (!s.EffectiveTo.HasValue || s.EffectiveTo.Value > utcFrom));

        containingSlice?.CloseAt(utcFrom);

        var newSlice = PersonNameHistory.Create(
            personId: Id,
            title: normTitle,
            firstName: normFirst,
            middleName: normMiddle,
            lastName: normLast,
            internationalTitle: normIntlTitle,
            internationalFirstName: normIntlFirst,
            internationalMiddleName: normIntlMiddle,
            internationalLastName: normIntlLast,
            effectiveFromUtc: utcFrom,
            effectiveToUtc: nextSlice?.EffectiveFrom,
            changeReason: reason);

        _nameHistory.Add(newSlice);

        var nowUtc = (currentClockUtc ?? DateTimeOffset.UtcNow).ToUniversalTime();
        SyncCurrentDenormalizedNameAt(nowUtc);

        RaisePersonUpdatedEvent();
        return newSlice;
    }

    public void SyncCurrentDenormalizedNameAt(DateTimeOffset asOfUtc)
    {
        var slice = GetNameSliceAsOf(asOfUtc);
        if (slice is null) return;

        Title = slice.Title;
        FirstName = slice.FirstName;
        MiddleName = slice.MiddleName;
        LastName = slice.LastName;
        InternationalTitle = slice.InternationalTitle;
        InternationalFirstName = slice.InternationalFirstName;
        InternationalMiddleName = slice.InternationalMiddleName;
        InternationalLastName = slice.InternationalLastName;
    }

    public PersonNameHistory? GetNameSliceAsOf(DateTimeOffset asOfUtc)
    {
        var utc = asOfUtc.ToUniversalTime();
        var exact = _nameHistory
            .Where(s => !s.IsDeleted)
            .OrderByDescending(s => s.EffectiveFrom)
            .FirstOrDefault(s => s.IsEffectiveAt(utc));

        return exact ?? _nameHistory
            .Where(s => !s.IsDeleted)
            .OrderBy(s => s.EffectiveFrom)
            .FirstOrDefault();
    }

    public bool UpdateSensitiveProfile(
        DateOnly? dateOfBirth,
        string? gender,
        string? nationalityCode,
        string? personalEmail,
        string? mobilePhone,
        Address? currentAddress)
    {
        EnsureNotDeleted();

        var resolvedGender = string.IsNullOrWhiteSpace(gender)
            ? Contracts.Constants.Gender.Unspecified
            : Contracts.Constants.Gender.FromKey(gender);
        var normNationality = PersonRules.NormalizeOptionalCountryCode(nationalityCode, nameof(nationalityCode));
        var normPersonalEmail = PersonRules.NormalizeOptionalEmail(personalEmail, nameof(personalEmail));
        var normMobile = PersonRules.NormalizeOptionalText(mobilePhone, PersonRules.MaxPhoneLength, nameof(mobilePhone));
        var normAddress = currentAddress ?? CurrentAddress;

        if (DateOfBirth == dateOfBirth &&
            string.Equals(Gender, resolvedGender.Key, StringComparison.Ordinal) &&
            string.Equals(NationalityCode, normNationality, StringComparison.Ordinal) &&
            string.Equals(PersonalEmail, normPersonalEmail, StringComparison.Ordinal) &&
            string.Equals(MobilePhone, normMobile, StringComparison.Ordinal) &&
            CurrentAddress == normAddress)
        {
            return false;
        }

        DateOfBirth = dateOfBirth;
        Gender = resolvedGender.Key;
        NationalityCode = normNationality;
        PersonalEmail = normPersonalEmail;
        MobilePhone = normMobile;
        CurrentAddress = normAddress;

        RaisePersonUpdatedEvent();
        return true;
    }

    public PersonIdentification UpsertIdentification(
        string? identificationRefId,
        string identificationType,
        string issuingCountryCode,
        string documentNumber,
        DateOnly? issuedDate,
        DateOnly? expiryDate,
        bool isPrimary,
        string? attachmentFileRefId)
    {
        EnsureNotDeleted();

        var resolvedType = IdentificationType.FromKey(identificationType);
        PersonIdentification target;

        if (!string.IsNullOrWhiteSpace(identificationRefId))
        {
            target = _identifications.FirstOrDefault(i => !i.IsDeleted && i.ReferenceId == identificationRefId.Trim())
                     ?? throw new InvalidOperationException($"Identification '{identificationRefId}' was not found on person '{ReferenceId}'.");

            target.Update(
                resolvedType.Key,
                issuingCountryCode,
                documentNumber,
                issuedDate,
                expiryDate,
                isPrimary,
                attachmentFileRefId);
        }
        else
        {
            target = PersonIdentification.Create(
                Id,
                resolvedType.Key,
                issuingCountryCode,
                documentNumber,
                issuedDate,
                expiryDate,
                isPrimary,
                attachmentFileRefId);

            _identifications.Add(target);
        }

        if (isPrimary)
        {
            foreach (var other in _identifications.Where(i => !i.IsDeleted && i.Id != target.Id && i.IdentificationType == target.IdentificationType))
            {
                other.SetPrimary(false);
            }
        }

        return target;
    }

    public void RemoveIdentification(string identificationRefId, string? deletedBy = null)
    {
        EnsureNotDeleted();
        var target = _identifications.FirstOrDefault(i => !i.IsDeleted && i.ReferenceId == identificationRefId.Trim())
                     ?? throw new InvalidOperationException($"Identification '{identificationRefId}' was not found on person '{ReferenceId}'.");

        target.Delete(deletedBy, DateTimeOffset.UtcNow);
    }

    public EmergencyContact UpsertEmergencyContact(
        string? emergencyContactRefId,
        string contactName,
        string relationship,
        string primaryPhone,
        string? secondaryPhone,
        int priorityOrder)
    {
        EnsureNotDeleted();

        if (!string.IsNullOrWhiteSpace(emergencyContactRefId))
        {
            var existing = _emergencyContacts.FirstOrDefault(c => !c.IsDeleted && c.ReferenceId == emergencyContactRefId.Trim())
                           ?? throw new InvalidOperationException($"Emergency contact '{emergencyContactRefId}' was not found on person '{ReferenceId}'.");

            existing.Update(contactName, relationship, primaryPhone, secondaryPhone, priorityOrder);
            return existing;
        }

        var created = EmergencyContact.Create(Id, contactName, relationship, primaryPhone, secondaryPhone, priorityOrder);
        _emergencyContacts.Add(created);
        return created;
    }

    public void RemoveEmergencyContact(string emergencyContactRefId, string? deletedBy = null)
    {
        EnsureNotDeleted();
        var target = _emergencyContacts.FirstOrDefault(c => !c.IsDeleted && c.ReferenceId == emergencyContactRefId.Trim())
                     ?? throw new InvalidOperationException($"Emergency contact '{emergencyContactRefId}' was not found on person '{ReferenceId}'.");

        target.Delete(deletedBy, DateTimeOffset.UtcNow);
    }

    public bool BindUser(string userId)
    {
        EnsureNotDeleted();
        var normalized = PersonRules.NormalizeRequiredText(userId, nameof(userId), PersonRules.MaxUserIdLength);

        if (string.Equals(UserId, normalized, StringComparison.Ordinal))
        {
            return false;
        }

        if (!IsActive)
        {
            throw new InvalidOperationException("Cannot bind an Identity user account to an inactive person.");
        }

        UserId = normalized;
        AddDomainEvent(DomainEvent.Create((eventId, ts) =>
            new PersonUserBoundDomainEvent(Id, ReferenceId, UserId, eventId, ts)));

        return true;
    }

    public string? UnbindUser()
    {
        EnsureNotDeleted();
        if (string.IsNullOrWhiteSpace(UserId))
        {
            return null;
        }

        var previous = UserId;
        UserId = null;

        AddDomainEvent(DomainEvent.Create((eventId, ts) =>
            new PersonUserUnboundDomainEvent(Id, ReferenceId, previous, eventId, ts)));

        return previous;
    }

    public bool Activate()
    {
        EnsureNotDeleted();
        if (IsActive) return false;

        IsActive = true;
        AddDomainEvent(DomainEvent.Create((eventId, ts) =>
            new PersonActivatedDomainEvent(Id, ReferenceId, eventId, ts)));
        return true;
    }

    public bool Deactivate()
    {
        EnsureNotDeleted();
        if (!IsActive) return false;

        IsActive = false;
        AddDomainEvent(DomainEvent.Create((eventId, ts) =>
            new PersonDeactivatedDomainEvent(Id, ReferenceId, eventId, ts)));
        return true;
    }

    public void Delete(string? deletedBy = null)
    {
        if (IsDeleted) return;

        var now = DateTimeOffset.UtcNow;
        IsDeleted = true;
        IsActive = false;
        DeletedBy = deletedBy;
        DeletedOnUtc = now;
        UserId = null;

        foreach (var slice in _nameHistory.Where(x => !x.IsDeleted))
        {
            slice.Delete(deletedBy, now);
        }

        foreach (var id in _identifications.Where(x => !x.IsDeleted))
        {
            id.Delete(deletedBy, now);
        }

        foreach (var ec in _emergencyContacts.Where(x => !x.IsDeleted))
        {
            ec.Delete(deletedBy, now);
        }

        AddDomainEvent(DomainEvent.Create((eventId, ts) =>
            new PersonDeletedDomainEvent(Id, ReferenceId, eventId, ts)));
    }

    private void RaisePersonUpdatedEvent()
    {
        AddDomainEvent(DomainEvent.Create((eventId, ts) =>
            new PersonUpdatedDomainEvent(
                PersonId: Id,
                PersonRefId: ReferenceId,
                FullName: FullName,
                InternationalFullName: InternationalFullName,
                PrimaryWorkEmail: PrimaryWorkEmail,
                EventId: eventId,
                OccurredOnUtc: ts)));
    }

    private void EnsureNotDeleted()
    {
        if (IsDeleted)
        {
            throw new InvalidOperationException($"Person '{ReferenceId}' has already been deleted.");
        }
    }
}

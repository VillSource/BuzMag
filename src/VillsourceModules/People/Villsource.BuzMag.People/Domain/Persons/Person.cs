using Villsource.BuzMag.MasterData.Contracts.Constants;
using FSH.Framework.Core.Domain;
using Villsource.BuzMag.People.Domain.Persons.Events;
using Villsource.ObjectValue;
using Villsource.Tool.UniqueKey;

namespace Villsource.BuzMag.People.Domain.Persons;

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
    public string Gender { get; private set; } = MasterData.Contracts.Constants.Gender.Unspecified.Key;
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
            ? MasterData.Contracts.Constants.Gender.Unspecified
            : MasterData.Contracts.Constants.Gender.FromKey(gender);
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

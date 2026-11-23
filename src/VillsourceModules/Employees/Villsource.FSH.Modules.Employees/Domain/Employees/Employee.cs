using FSH.Framework.Core.Domain;
using Villsource.FSH.Modules.Employees.Contracts.Constants;
using Villsource.FSH.Modules.Employees.Domain.Contracts;
using Villsource.FSH.Modules.Employees.Domain.Employees.Events;
using Villsource.FSH.Modules.Employees.Domain.Employments;
using Villsource.ObjectValue;
using Villsource.Tool.UniqueKey;

namespace Villsource.FSH.Modules.Employees.Domain.Employees;

public sealed partial class Employee : BaseEntity<Guid>, IAuditableEntity, ISoftDeletable
{
    private readonly List<Employment> _employments = [];
    private readonly List<EmploymentContract> _contracts = [];

    private Employee() { }

    // 1. Identity & Organizational Scope
    public string ReferenceId { get; } = VillsourceId.Key;
    public string LegalEntityRefId { get; private set; } = default!;
    public string EmployeeCode { get; private set; } = default!;
    public string? UserId { get; private set; }

    // 2. Bilingual Name & Directory Profile
    public string Title { get; private set; } = default!;
    public string FirstName { get; private set; } = default!;
    public string? MiddleName { get; private set; }
    public string LastName { get; private set; } = default!;
    public string InternationalTitle { get; private set; } = default!;
    public string InternationalFirstName { get; private set; } = default!;
    public string? InternationalMiddleName { get; private set; }
    public string InternationalLastName { get; private set; } = default!;
    public string? Nickname { get; private set; }

    // 3. Contact & Address
    public string WorkEmail { get; private set; } = default!;
    public string? PersonalEmail { get; private set; }
    public string? WorkPhone { get; private set; }
    public string? MobilePhone { get; private set; }
    public string? AvatarUrl { get; private set; }
    public Address Address { get; private set; } = Address.Empty();

    // 4. Sensitive HR Personal Profile
    public DateOnly? DateOfBirth { get; private set; }
    public string Gender { get; private set; } = global::Villsource.FSH.Modules.Employees.Contracts.Constants.Gender.Unspecified.Key;
    public string? Nationality { get; private set; }
    public string? NationalId { get; private set; }
    public string? PassportNumber { get; private set; }
    public string? EmergencyContactName { get; private set; }
    public string? EmergencyContactRelationship { get; private set; }
    public string? EmergencyContactPhone { get; private set; }

    // 5. Employment Lifecycle
    public string EmploymentType { get; private set; } = global::Villsource.FSH.Modules.Employees.Contracts.Constants.EmploymentType.FullTime.Key;
    public string Status { get; private set; } = EmployeeStatus.Active.Key;
    public DateTimeOffset HireDate { get; private set; }
    public DateTimeOffset? ProbationEndDate { get; private set; }
    public DateTimeOffset? TerminationDate { get; private set; }
    public string? TerminationReason { get; private set; }
    public bool IsActive { get; private set; } = true;

    public IReadOnlyCollection<Employment> Employments => _employments.AsReadOnly();
    public IReadOnlyCollection<EmploymentContract> Contracts => _contracts.AsReadOnly();

    public static Employee Create(
        string legalEntityRefId,
        string employeeCode,
        string title,
        string firstName,
        string lastName,
        string internationalTitle,
        string internationalFirstName,
        string internationalLastName,
        string workEmail,
        string employmentType,
        string status,
        DateTimeOffset hireDate,
        string? middleName = null,
        string? internationalMiddleName = null,
        string? nickname = null,
        string? userId = null,
        string? personalEmail = null,
        string? workPhone = null,
        string? mobilePhone = null,
        string? avatarUrl = null,
        Address? address = null,
        DateOnly? dateOfBirth = null,
        string? gender = null,
        string? nationality = null,
        string? nationalId = null,
        string? passportNumber = null,
        string? emergencyContactName = null,
        string? emergencyContactRelationship = null,
        string? emergencyContactPhone = null,
        DateTimeOffset? probationEndDate = null,
        bool isActive = true)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(legalEntityRefId);
        ArgumentException.ThrowIfNullOrWhiteSpace(title);
        ArgumentException.ThrowIfNullOrWhiteSpace(firstName);
        ArgumentException.ThrowIfNullOrWhiteSpace(lastName);
        ArgumentException.ThrowIfNullOrWhiteSpace(internationalTitle);
        ArgumentException.ThrowIfNullOrWhiteSpace(internationalFirstName);
        ArgumentException.ThrowIfNullOrWhiteSpace(internationalLastName);

        var normalizedCode = EmployeeRules.NormalizeAndValidateEmployeeCode(employeeCode);
        var normalizedWorkEmail = EmployeeRules.NormalizeAndValidateEmail(workEmail, nameof(workEmail));
        var normalizedPersonalEmail = EmployeeRules.NormalizeOptionalEmail(personalEmail, nameof(personalEmail));
        var resolvedEmploymentType = global::Villsource.FSH.Modules.Employees.Contracts.Constants.EmploymentType.FromKey(employmentType);
        var resolvedStatus = EmployeeStatus.FromKey(status);
        var resolvedGender = string.IsNullOrWhiteSpace(gender)
            ? global::Villsource.FSH.Modules.Employees.Contracts.Constants.Gender.Unspecified
            : global::Villsource.FSH.Modules.Employees.Contracts.Constants.Gender.FromKey(gender);

        if (resolvedStatus == EmployeeStatus.Terminated)
        {
            throw new InvalidOperationException("Cannot create an employee directly in Terminated status.");
        }

        var utcHire = hireDate.ToUniversalTime();
        var utcProbation = probationEndDate?.ToUniversalTime();
        EmployeeRules.ValidateEmploymentDates(utcHire, utcProbation, null);

        var normalizedUserId = EmployeeRules.NormalizeOptional(userId);

        var entity = new Employee
        {
            Id = Guid.CreateVersion7(),
            LegalEntityRefId = legalEntityRefId.Trim(),
            EmployeeCode = normalizedCode,
            UserId = normalizedUserId,
            Title = title.Trim(),
            FirstName = firstName.Trim(),
            MiddleName = EmployeeRules.NormalizeOptional(middleName),
            LastName = lastName.Trim(),
            InternationalTitle = internationalTitle.Trim(),
            InternationalFirstName = internationalFirstName.Trim(),
            InternationalMiddleName = EmployeeRules.NormalizeOptional(internationalMiddleName),
            InternationalLastName = internationalLastName.Trim(),
            Nickname = EmployeeRules.NormalizeOptional(nickname),
            WorkEmail = normalizedWorkEmail,
            PersonalEmail = normalizedPersonalEmail,
            WorkPhone = EmployeeRules.NormalizeOptional(workPhone),
            MobilePhone = EmployeeRules.NormalizeOptional(mobilePhone),
            AvatarUrl = EmployeeRules.NormalizeOptional(avatarUrl),
            Address = address ?? Address.Empty(),
            DateOfBirth = dateOfBirth,
            Gender = resolvedGender.Key,
            Nationality = EmployeeRules.NormalizeOptional(nationality),
            NationalId = EmployeeRules.NormalizeOptional(nationalId),
            PassportNumber = EmployeeRules.NormalizeOptional(passportNumber),
            EmergencyContactName = EmployeeRules.NormalizeOptional(emergencyContactName),
            EmergencyContactRelationship = EmployeeRules.NormalizeOptional(emergencyContactRelationship),
            EmergencyContactPhone = EmployeeRules.NormalizeOptional(emergencyContactPhone),
            EmploymentType = resolvedEmploymentType.Key,
            Status = resolvedStatus.Key,
            HireDate = utcHire,
            ProbationEndDate = utcProbation,
            IsActive = isActive
        };

        entity.AddDomainEvent(DomainEvent.Create((eventId, ts) =>
            new EmployeeCreatedDomainEvent(
                EmployeeId: entity.Id,
                EmployeeRefId: entity.ReferenceId,
                LegalEntityRefId: entity.LegalEntityRefId,
                EmployeeCode: entity.EmployeeCode,
                WorkEmail: entity.WorkEmail,
                UserId: entity.UserId,
                EventId: eventId,
                OccurredOnUtc: ts)));

        return entity;
    }

    public bool Update(
        string employeeCode,
        string title,
        string firstName,
        string lastName,
        string internationalTitle,
        string internationalFirstName,
        string internationalLastName,
        string workEmail,
        string employmentType,
        DateTimeOffset hireDate,
        string? middleName = null,
        string? internationalMiddleName = null,
        string? nickname = null,
        string? personalEmail = null,
        string? workPhone = null,
        string? mobilePhone = null,
        string? avatarUrl = null,
        Address? address = null,
        DateOnly? dateOfBirth = null,
        string? gender = null,
        string? nationality = null,
        string? nationalId = null,
        string? passportNumber = null,
        string? emergencyContactName = null,
        string? emergencyContactRelationship = null,
        string? emergencyContactPhone = null,
        DateTimeOffset? probationEndDate = null)
    {
        EnsureNotDeleted();

        ArgumentException.ThrowIfNullOrWhiteSpace(title);
        ArgumentException.ThrowIfNullOrWhiteSpace(firstName);
        ArgumentException.ThrowIfNullOrWhiteSpace(lastName);
        ArgumentException.ThrowIfNullOrWhiteSpace(internationalTitle);
        ArgumentException.ThrowIfNullOrWhiteSpace(internationalFirstName);
        ArgumentException.ThrowIfNullOrWhiteSpace(internationalLastName);

        var normalizedCode = EmployeeRules.NormalizeAndValidateEmployeeCode(employeeCode);
        var normalizedWorkEmail = EmployeeRules.NormalizeAndValidateEmail(workEmail, nameof(workEmail));
        var normalizedPersonalEmail = EmployeeRules.NormalizeOptionalEmail(personalEmail, nameof(personalEmail));
        var resolvedEmploymentType = global::Villsource.FSH.Modules.Employees.Contracts.Constants.EmploymentType.FromKey(employmentType);
        var resolvedGender = string.IsNullOrWhiteSpace(gender)
            ? global::Villsource.FSH.Modules.Employees.Contracts.Constants.Gender.Unspecified
            : global::Villsource.FSH.Modules.Employees.Contracts.Constants.Gender.FromKey(gender);

        var utcHire = hireDate.ToUniversalTime();
        var utcProbation = probationEndDate?.ToUniversalTime();
        EmployeeRules.ValidateEmploymentDates(utcHire, utcProbation, TerminationDate);

        var normTitle = title.Trim();
        var normFirst = firstName.Trim();
        var normMiddle = EmployeeRules.NormalizeOptional(middleName);
        var normLast = lastName.Trim();
        var normIntlTitle = internationalTitle.Trim();
        var normIntlFirst = internationalFirstName.Trim();
        var normIntlMiddle = EmployeeRules.NormalizeOptional(internationalMiddleName);
        var normIntlLast = internationalLastName.Trim();
        var normNick = EmployeeRules.NormalizeOptional(nickname);
        var normWorkPhone = EmployeeRules.NormalizeOptional(workPhone);
        var normMobilePhone = EmployeeRules.NormalizeOptional(mobilePhone);
        var normAvatar = EmployeeRules.NormalizeOptional(avatarUrl);
        var normAddress = address ?? Address;
        var normNationality = EmployeeRules.NormalizeOptional(nationality);
        var normNationalId = EmployeeRules.NormalizeOptional(nationalId);
        var normPassport = EmployeeRules.NormalizeOptional(passportNumber);
        var normEmergencyName = EmployeeRules.NormalizeOptional(emergencyContactName);
        var normEmergencyRel = EmployeeRules.NormalizeOptional(emergencyContactRelationship);
        var normEmergencyPhone = EmployeeRules.NormalizeOptional(emergencyContactPhone);

        if (string.Equals(EmployeeCode, normalizedCode, StringComparison.Ordinal) &&
            string.Equals(Title, normTitle, StringComparison.Ordinal) &&
            string.Equals(FirstName, normFirst, StringComparison.Ordinal) &&
            string.Equals(MiddleName, normMiddle, StringComparison.Ordinal) &&
            string.Equals(LastName, normLast, StringComparison.Ordinal) &&
            string.Equals(InternationalTitle, normIntlTitle, StringComparison.Ordinal) &&
            string.Equals(InternationalFirstName, normIntlFirst, StringComparison.Ordinal) &&
            string.Equals(InternationalMiddleName, normIntlMiddle, StringComparison.Ordinal) &&
            string.Equals(InternationalLastName, normIntlLast, StringComparison.Ordinal) &&
            string.Equals(Nickname, normNick, StringComparison.Ordinal) &&
            string.Equals(WorkEmail, normalizedWorkEmail, StringComparison.Ordinal) &&
            string.Equals(PersonalEmail, normalizedPersonalEmail, StringComparison.Ordinal) &&
            string.Equals(WorkPhone, normWorkPhone, StringComparison.Ordinal) &&
            string.Equals(MobilePhone, normMobilePhone, StringComparison.Ordinal) &&
            string.Equals(AvatarUrl, normAvatar, StringComparison.Ordinal) &&
            Address == normAddress &&
            DateOfBirth == dateOfBirth &&
            string.Equals(Gender, resolvedGender.Key, StringComparison.Ordinal) &&
            string.Equals(Nationality, normNationality, StringComparison.Ordinal) &&
            string.Equals(NationalId, normNationalId, StringComparison.Ordinal) &&
            string.Equals(PassportNumber, normPassport, StringComparison.Ordinal) &&
            string.Equals(EmergencyContactName, normEmergencyName, StringComparison.Ordinal) &&
            string.Equals(EmergencyContactRelationship, normEmergencyRel, StringComparison.Ordinal) &&
            string.Equals(EmergencyContactPhone, normEmergencyPhone, StringComparison.Ordinal) &&
            string.Equals(EmploymentType, resolvedEmploymentType.Key, StringComparison.Ordinal) &&
            HireDate == utcHire &&
            ProbationEndDate == utcProbation)
        {
            return false;
        }

        EmployeeCode = normalizedCode;
        Title = normTitle;
        FirstName = normFirst;
        MiddleName = normMiddle;
        LastName = normLast;
        InternationalTitle = normIntlTitle;
        InternationalFirstName = normIntlFirst;
        InternationalMiddleName = normIntlMiddle;
        InternationalLastName = normIntlLast;
        Nickname = normNick;
        WorkEmail = normalizedWorkEmail;
        PersonalEmail = normalizedPersonalEmail;
        WorkPhone = normWorkPhone;
        MobilePhone = normMobilePhone;
        AvatarUrl = normAvatar;
        Address = normAddress;
        DateOfBirth = dateOfBirth;
        Gender = resolvedGender.Key;
        Nationality = normNationality;
        NationalId = normNationalId;
        PassportNumber = normPassport;
        EmergencyContactName = normEmergencyName;
        EmergencyContactRelationship = normEmergencyRel;
        EmergencyContactPhone = normEmergencyPhone;
        EmploymentType = resolvedEmploymentType.Key;
        HireDate = utcHire;
        ProbationEndDate = utcProbation;

        AddDomainEvent(DomainEvent.Create((eventId, ts) =>
            new EmployeeUpdatedDomainEvent(
                EmployeeId: Id,
                EmployeeRefId: ReferenceId,
                LegalEntityRefId: LegalEntityRefId,
                EmployeeCode: EmployeeCode,
                WorkEmail: WorkEmail,
                EventId: eventId,
                OccurredOnUtc: ts)));

        return true;
    }

    public void ChangeStatus(string newStatus)
    {
        EnsureNotDeleted();
        var resolved = EmployeeStatus.FromKey(newStatus);
        if (resolved == EmployeeStatus.Terminated)
        {
            throw new InvalidOperationException("Use Terminate to transition an employee to Terminated status.");
        }

        if (Status == EmployeeStatus.Terminated.Key)
        {
            throw new InvalidOperationException("Cannot change status of a terminated employee.");
        }

        if (string.Equals(Status, resolved.Key, StringComparison.Ordinal))
        {
            return;
        }

        var previous = Status;
        Status = resolved.Key;

        AddDomainEvent(DomainEvent.Create((eventId, ts) =>
            new EmployeeStatusChangedDomainEvent(
                EmployeeId: Id,
                EmployeeRefId: ReferenceId,
                PreviousStatus: previous,
                NewStatus: Status,
                EventId: eventId,
                OccurredOnUtc: ts)));
    }

    public bool BindUser(string userId)
    {
        EnsureNotDeleted();
        ArgumentException.ThrowIfNullOrWhiteSpace(userId);
        var normalized = userId.Trim();

        if (string.Equals(UserId, normalized, StringComparison.Ordinal))
        {
            return false;
        }

        if (Status == EmployeeStatus.Terminated.Key)
        {
            throw new InvalidOperationException("Cannot bind a user account to a terminated employee.");
        }

        UserId = normalized;
        AddDomainEvent(DomainEvent.Create((eventId, ts) =>
            new EmployeeUserBoundDomainEvent(
                EmployeeId: Id,
                EmployeeRefId: ReferenceId,
                UserId: UserId,
                EventId: eventId,
                OccurredOnUtc: ts)));

        return true;
    }

    public bool UnbindUser()
    {
        EnsureNotDeleted();
        if (string.IsNullOrWhiteSpace(UserId))
        {
            return false;
        }

        var previousUserId = UserId;
        UserId = null;

        AddDomainEvent(DomainEvent.Create((eventId, ts) =>
            new EmployeeUserUnboundDomainEvent(
                EmployeeId: Id,
                EmployeeRefId: ReferenceId,
                PreviousUserId: previousUserId,
                EventId: eventId,
                OccurredOnUtc: ts)));

        return true;
    }

    public void Activate()
    {
        EnsureNotDeleted();
        if (Status == EmployeeStatus.Terminated.Key)
        {
            throw new InvalidOperationException("Cannot activate a terminated employee.");
        }

        if (IsActive) return;

        IsActive = true;
        AddDomainEvent(DomainEvent.Create((eventId, ts) =>
            new EmployeeActivatedDomainEvent(
                EmployeeId: Id,
                EmployeeRefId: ReferenceId,
                EventId: eventId,
                OccurredOnUtc: ts)));
    }

    public void Deactivate()
    {
        EnsureNotDeleted();
        if (!IsActive) return;

        IsActive = false;
        AddDomainEvent(DomainEvent.Create((eventId, ts) =>
            new EmployeeDeactivatedDomainEvent(
                EmployeeId: Id,
                EmployeeRefId: ReferenceId,
                EventId: eventId,
                OccurredOnUtc: ts)));
    }

    public void Terminate(DateTimeOffset terminationDate, string? reason = null)
    {
        EnsureNotDeleted();
        if (Status == EmployeeStatus.Terminated.Key)
        {
            throw new InvalidOperationException($"Employee '{ReferenceId}' is already terminated.");
        }

        var utcTermination = terminationDate.ToUniversalTime();
        EmployeeRules.ValidateEmploymentDates(HireDate, ProbationEndDate, utcTermination);

        Status = EmployeeStatus.Terminated.Key;
        TerminationDate = utcTermination;
        TerminationReason = EmployeeRules.NormalizeOptional(reason);
        IsActive = false;

        foreach (var employment in _employments.Where(a => !a.IsDeleted && a.IsActive))
        {
            employment.End(utcTermination, TerminationReason ?? "Employment terminated");
        }

        foreach (var contract in _contracts.Where(c => !c.IsDeleted && c.Status != ContractStatus.Terminated.Key && c.Status != ContractStatus.Renewed.Key))
        {
            contract.Terminate(utcTermination, TerminationReason ?? "Employment terminated");
        }

        AddDomainEvent(DomainEvent.Create((eventId, ts) =>
            new EmployeeTerminatedDomainEvent(
                EmployeeId: Id,
                EmployeeRefId: ReferenceId,
                UserId: UserId,
                TerminationDate: utcTermination,
                Reason: TerminationReason,
                EventId: eventId,
                OccurredOnUtc: ts)));
    }

    public void Delete(string? deletedBy = null)
    {
        if (IsDeleted) return;

        if (_employments.Any(a => !a.IsDeleted && a.IsActive))
        {
            throw new InvalidOperationException(
                "Cannot delete an employee while active employments still exist.");
        }

        if (_contracts.Any(c => !c.IsDeleted && c.IsActive))
        {
            throw new InvalidOperationException(
                "Cannot delete an employee while active employment contracts still exist.");
        }

        DeletedOnUtc = DateTimeOffset.UtcNow;
        DeletedBy = deletedBy;
        IsDeleted = true;
        IsActive = false;
        UserId = null;

        AddDomainEvent(DomainEvent.Create((eventId, ts) =>
            new EmployeeDeletedDomainEvent(
                EmployeeId: Id,
                EmployeeRefId: ReferenceId,
                EventId: eventId,
                OccurredOnUtc: ts)));
    }

    private void EnsureNotDeleted()
    {
        if (IsDeleted)
        {
            throw new InvalidOperationException($"Employee '{ReferenceId}' has already been deleted.");
        }
    }
}

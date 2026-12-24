using Villsource.ObjectValue;

namespace Villsource.FSH.Modules.People.Features.v1.Persons.Endpoints;

public sealed record UpdatePersonContactRequest(
    string PrimaryWorkEmail,
    string? Nickname = null,
    string? WorkPhone = null,
    string? AvatarFileRefId = null,
    string? Reason = null);

public sealed record ChangePersonLegalNameRequest(
    string Title,
    string FirstName,
    string LastName,
    string InternationalTitle,
    string InternationalFirstName,
    string InternationalLastName,
    DateTimeOffset EffectiveFromUtc,
    string? MiddleName = null,
    string? InternationalMiddleName = null,
    string? Reason = null);

public sealed record UpdatePersonSensitiveRequest(
    DateOnly? DateOfBirth = null,
    string? Gender = null,
    string? NationalityCode = null,
    string? PersonalEmail = null,
    string? MobilePhone = null,
    Address? CurrentAddress = null,
    string? Reason = null);

public sealed record UpsertIdentificationRequest(
    string IdentificationType,
    string IssuingCountryCode,
    string DocumentNumber,
    string? IdentificationRefId = null,
    DateOnly? IssuedDate = null,
    DateOnly? ExpiryDate = null,
    bool IsPrimary = false,
    string? AttachmentFileRefId = null,
    string? Reason = null);

public sealed record UpsertEmergencyContactRequest(
    string ContactName,
    string Relationship,
    string PrimaryPhone,
    string? EmergencyContactRefId = null,
    string? SecondaryPhone = null,
    int PriorityOrder = 1);

public sealed record BindUserRequest(string UserId, string? Reason = null);
public sealed record ReasonOnlyRequest(string? Reason = null);

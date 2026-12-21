using FSH.Framework.Shared.Persistence;
using Mediator;
using Villsource.ObjectValue;

namespace Villsource.FSH.Modules.People.Contracts.v1.Persons;

// ── DTOs ──────────────────────────────────────────────────────────────────────

public sealed record PersonNameSliceDto(
    string ReferenceId,
    string Title,
    string FirstName,
    string? MiddleName,
    string LastName,
    string FullName,
    string InternationalTitle,
    string InternationalFirstName,
    string? InternationalMiddleName,
    string InternationalLastName,
    string InternationalFullName,
    DateTimeOffset EffectiveFrom,
    DateTimeOffset? EffectiveTo,
    string? ChangeReason,
    Guid? SourceTransactionId);

public sealed record PersonIdentificationDto(
    string ReferenceId,
    string IdentificationType,
    string IssuingCountryCode,
    string DocumentNumber,
    DateOnly? IssuedDate,
    DateOnly? ExpiryDate,
    bool IsPrimary,
    string? AttachmentFileRefId);

public sealed record EmergencyContactDto(
    string ReferenceId,
    string ContactName,
    string Relationship,
    string PrimaryPhone,
    string? SecondaryPhone,
    int PriorityOrder);

public sealed record PersonSensitiveProfileDto(
    DateOnly? DateOfBirth,
    string Gender,
    string? NationalityCode,
    string? PersonalEmail,
    string? MobilePhone,
    Address CurrentAddress,
    IReadOnlyList<PersonIdentificationDto> Identifications,
    IReadOnlyList<EmergencyContactDto> EmergencyContacts);

public sealed record PersonSummaryDto(
    string ReferenceId,
    string? UserId,
    string Title,
    string FirstName,
    string? MiddleName,
    string LastName,
    string FullName,
    string InternationalTitle,
    string InternationalFirstName,
    string? InternationalMiddleName,
    string InternationalLastName,
    string InternationalFullName,
    string? Nickname,
    string PrimaryWorkEmail,
    string? WorkPhone,
    string? AvatarFileRefId,
    bool IsActive,
    int ActiveRelationshipCount,
    DateTimeOffset CreatedOnUtc);

public sealed record PersonDetailDto(
    string ReferenceId,
    string? UserId,
    string Title,
    string FirstName,
    string? MiddleName,
    string LastName,
    string FullName,
    string InternationalTitle,
    string InternationalFirstName,
    string? InternationalMiddleName,
    string InternationalLastName,
    string InternationalFullName,
    string? Nickname,
    string PrimaryWorkEmail,
    string? WorkPhone,
    string? AvatarFileRefId,
    bool IsActive,
    DateTimeOffset? EvaluatedAsOfUtc,
    PersonSensitiveProfileDto? SensitiveProfile,
    IReadOnlyList<PersonNameSliceDto> NameHistory,
    DateTimeOffset CreatedOnUtc,
    DateTimeOffset? LastModifiedOnUtc);

// ── Commands ──────────────────────────────────────────────────────────────────

public sealed record CreatePersonCommand(
    string Title,
    string FirstName,
    string LastName,
    string InternationalTitle,
    string InternationalFirstName,
    string InternationalLastName,
    string PrimaryWorkEmail,
    string? MiddleName = null,
    string? InternationalMiddleName = null,
    string? Nickname = null,
    string? UserId = null,
    string? PersonalEmail = null,
    string? WorkPhone = null,
    string? MobilePhone = null,
    string? AvatarFileRefId = null,
    Address? CurrentAddress = null,
    DateOnly? DateOfBirth = null,
    string? Gender = null,
    string? NationalityCode = null,
    DateTimeOffset? EffectiveFromUtc = null,
    string? SourceChannel = null,
    string? SourceDocumentRef = null) : IRequest<string>;

public sealed record UpdatePersonContactProfileCommand(
    string PersonRefId,
    string PrimaryWorkEmail,
    string? Nickname = null,
    string? WorkPhone = null,
    string? AvatarFileRefId = null,
    string? Reason = null,
    string? SourceChannel = null,
    string? SourceDocumentRef = null) : IRequest<string>;

public sealed record ChangePersonLegalNameCommand(
    string PersonRefId,
    string Title,
    string FirstName,
    string LastName,
    string InternationalTitle,
    string InternationalFirstName,
    string InternationalLastName,
    DateTimeOffset EffectiveFromUtc,
    string? MiddleName = null,
    string? InternationalMiddleName = null,
    string? Reason = null,
    string? SourceChannel = null,
    string? SourceDocumentRef = null) : IRequest<string>;

public sealed record UpdatePersonSensitiveProfileCommand(
    string PersonRefId,
    DateOnly? DateOfBirth = null,
    string? Gender = null,
    string? NationalityCode = null,
    string? PersonalEmail = null,
    string? MobilePhone = null,
    Address? CurrentAddress = null,
    string? Reason = null,
    string? SourceChannel = null,
    string? SourceDocumentRef = null) : IRequest<string>;

public sealed record UpsertPersonIdentificationCommand(
    string PersonRefId,
    string IdentificationType,
    string IssuingCountryCode,
    string DocumentNumber,
    string? IdentificationRefId = null,
    DateOnly? IssuedDate = null,
    DateOnly? ExpiryDate = null,
    bool IsPrimary = false,
    string? AttachmentFileRefId = null,
    string? Reason = null) : IRequest<string>;

public sealed record RemovePersonIdentificationCommand(
    string PersonRefId,
    string IdentificationRefId,
    string? Reason = null) : IRequest<string>;

public sealed record UpsertEmergencyContactCommand(
    string PersonRefId,
    string ContactName,
    string Relationship,
    string PrimaryPhone,
    string? EmergencyContactRefId = null,
    string? SecondaryPhone = null,
    int PriorityOrder = 1) : IRequest<string>;

public sealed record RemoveEmergencyContactCommand(
    string PersonRefId,
    string EmergencyContactRefId) : IRequest<string>;

public sealed record BindPersonUserCommand(
    string PersonRefId,
    string UserId,
    string? Reason = null) : IRequest<string>;

public sealed record UnbindPersonUserCommand(
    string PersonRefId,
    string? Reason = null) : IRequest<string>;

public sealed record ActivatePersonCommand(
    string PersonRefId,
    string? Reason = null) : IRequest<string>;

public sealed record DeactivatePersonCommand(
    string PersonRefId,
    string? Reason = null) : IRequest<string>;

public sealed record DeletePersonCommand(
    string PersonRefId,
    string? Reason = null) : IRequest<string>;

// ── Queries ───────────────────────────────────────────────────────────────────

public sealed record GetPersonByRefIdQuery(
    string PersonRefId,
    DateTimeOffset? AsOfUtc = null,
    bool IncludeSensitive = false) : IRequest<PersonDetailDto>;

public sealed record GetPersonByUserIdQuery(
    string UserId,
    DateTimeOffset? AsOfUtc = null,
    bool IncludeSensitive = false) : IRequest<PersonDetailDto>;

public sealed record GetPersonNameHistoryQuery(
    string PersonRefId) : IRequest<IReadOnlyList<PersonNameSliceDto>>;

public sealed record SearchPersonsQuery : IPagedQuery, IRequest<PagedResponse<PersonSummaryDto>>
{
    public int? PageNumber { get; set; }
    public int? PageSize { get; set; }
    public string? Sort { get; set; }
    public string? Keyword { get; set; }
    public string? LegalEntityRefId { get; set; }
    public bool? HasBoundUser { get; set; }
    public bool? IsActive { get; set; }
}

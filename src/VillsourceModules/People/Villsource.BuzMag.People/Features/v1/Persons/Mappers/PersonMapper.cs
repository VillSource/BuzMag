using Villsource.BuzMag.MasterData.Contracts.Constants;
using System.Diagnostics.CodeAnalysis;
using Riok.Mapperly.Abstractions;
using Villsource.BuzMag.People.Contracts.v1.Persons;
using Villsource.BuzMag.People.Domain.Persons;

namespace Villsource.BuzMag.People.Features.v1.Persons.Mappers;

internal sealed record PersonProfileSnapshot(
    string ReferenceId,
    string? UserId,
    string Title,
    string FirstName,
    string? MiddleName,
    string LastName,
    string InternationalTitle,
    string InternationalFirstName,
    string? InternationalMiddleName,
    string InternationalLastName,
    string? Nickname,
    string PrimaryWorkEmail,
    string? WorkPhone,
    bool IsActive);

internal sealed record PersonLegalNameSnapshot(
    string NameSliceRefId,
    string Title,
    string FirstName,
    string? MiddleName,
    string LastName,
    string InternationalTitle,
    string InternationalFirstName,
    string? InternationalMiddleName,
    string InternationalLastName,
    DateTimeOffset EffectiveFrom,
    DateTimeOffset? EffectiveTo);

internal sealed record PersonSensitiveSnapshot(
    string Gender,
    string? NationalityCode,
    bool HasDob);

internal sealed record PersonIdentificationSnapshot(
    string ReferenceId,
    string IdentificationType,
    string IssuingCountryCode,
    DateOnly? ExpiryDate,
    bool IsPrimary);

internal sealed record EmergencyContactSnapshot(
    string ReferenceId,
    string Relationship,
    int PriorityOrder);

[Mapper(RequiredMappingStrategy = RequiredMappingStrategy.Target)]
internal static partial class PersonMapper
{
    internal static partial PersonNameSliceDto ToNameSliceDto(this PersonNameHistory slice);

    internal static partial PersonIdentificationDto ToIdentificationDto(this PersonIdentification id);

    internal static partial EmergencyContactDto ToEmergencyContactDto(this EmergencyContact contact);

    internal static partial PersonProfileSnapshot ToProfileSnapshot(this Person person);

    [MapProperty(nameof(PersonNameHistory.ReferenceId), nameof(PersonLegalNameSnapshot.NameSliceRefId))]
    internal static partial PersonLegalNameSnapshot ToLegalNameSnapshot(this PersonNameHistory slice);

    internal static partial PersonIdentificationSnapshot ToIdentificationSnapshot(this PersonIdentification id);

    internal static partial EmergencyContactSnapshot ToEmergencyContactSnapshot(this EmergencyContact contact);

    [MapPropertyFromSource(nameof(PersonSensitiveSnapshot.HasDob), Use = nameof(GetHasDob))]
    internal static partial PersonSensitiveSnapshot ToSensitiveSnapshot(this Person person);

    [MapPropertyFromSource(nameof(PersonSensitiveProfileDto.Identifications), Use = nameof(MapIdentifications))]
    [MapPropertyFromSource(nameof(PersonSensitiveProfileDto.EmergencyContacts), Use = nameof(MapEmergencyContacts))]
    internal static partial PersonSensitiveProfileDto ToSensitiveProfileDto(this Person person);

    [MapValue(nameof(PersonDetailDto.EvaluatedAsOfUtc), null)]
    [MapValue(nameof(PersonDetailDto.SensitiveProfile), null)]
    [MapPropertyFromSource(nameof(PersonDetailDto.NameHistory), Use = nameof(MapNameHistory))]
    [MapPropertyFromSource(nameof(PersonDetailDto.CreatedOnUtc), Use = nameof(GetCreatedOnUtc))]
    [MapPropertyFromSource(nameof(PersonDetailDto.LastModifiedOnUtc), Use = nameof(GetLastModifiedOnUtc))]
    private static partial PersonDetailDto ToBaseDetailDto(this Person person);

    internal static PersonDetailDto ToDetailDto(this Person person, DateTimeOffset? asOfUtc, bool includeSensitive)
    {
        ArgumentNullException.ThrowIfNull(person);

        var evaluatedUtc = asOfUtc?.ToUniversalTime();
        var slice = evaluatedUtc.HasValue ? person.GetNameSliceAsOf(evaluatedUtc.Value) : null;
        var baseDto = person.ToBaseDetailDto();

        var title = slice?.Title ?? baseDto.Title;
        var first = slice?.FirstName ?? baseDto.FirstName;
        var middle = slice is not null ? slice.MiddleName : baseDto.MiddleName;
        var last = slice?.LastName ?? baseDto.LastName;
        var intlTitle = slice?.InternationalTitle ?? baseDto.InternationalTitle;
        var intlFirst = slice?.InternationalFirstName ?? baseDto.InternationalFirstName;
        var intlMiddle = slice is not null ? slice.InternationalMiddleName : baseDto.InternationalMiddleName;
        var intlLast = slice?.InternationalLastName ?? baseDto.InternationalLastName;

        return baseDto with
        {
            Title = title,
            FirstName = first,
            MiddleName = middle,
            LastName = last,
            FullName = PersonRules.FormatFullName(title, first, middle, last),
            InternationalTitle = intlTitle,
            InternationalFirstName = intlFirst,
            InternationalMiddleName = intlMiddle,
            InternationalLastName = intlLast,
            InternationalFullName = PersonRules.FormatFullName(intlTitle, intlFirst, intlMiddle, intlLast),
            EvaluatedAsOfUtc = evaluatedUtc,
            SensitiveProfile = includeSensitive ? person.ToSensitiveProfileDto() : null
        };
    }

    internal static IReadOnlyList<PersonNameSliceDto> MapNameHistory(Person person) =>
        person.NameHistory
            .Where(n => !n.IsDeleted)
            .OrderByDescending(n => n.EffectiveFrom)
            .Select(ToNameSliceDto)
            .ToList();

    [SuppressMessage("Performance", "CA1859:Use concrete types when possible for improved performance")]
    private static IReadOnlyList<PersonIdentificationDto> MapIdentifications(Person person) =>
        person.Identifications
            .Where(i => !i.IsDeleted)
            .OrderByDescending(i => i.IsPrimary)
            .ThenBy(i => i.IdentificationType, StringComparer.Ordinal)
            .Select(ToIdentificationDto)
            .ToList();

    [SuppressMessage("Performance", "CA1859:Use concrete types when possible for improved performance")]
    private static IReadOnlyList<EmergencyContactDto> MapEmergencyContacts(Person person) =>
        person.EmergencyContacts
            .Where(e => !e.IsDeleted)
            .OrderBy(e => e.PriorityOrder)
            .Select(ToEmergencyContactDto)
            .ToList();

    private static bool GetHasDob(Person person) => person.DateOfBirth.HasValue;
    private static DateTimeOffset GetCreatedOnUtc(Person person) => person.CreatedOnUtc;
    private static DateTimeOffset? GetLastModifiedOnUtc(Person person) => person.LastModifiedOnUtc;
}

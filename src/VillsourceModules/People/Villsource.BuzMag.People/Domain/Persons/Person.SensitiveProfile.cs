using Villsource.BuzMag.MasterData.Contracts.Constants;
using Villsource.BuzMag.People.Contracts.Constants;
using Villsource.ObjectValue;

namespace Villsource.BuzMag.People.Domain.Persons;

public sealed partial class Person
{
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
            ? MasterData.Contracts.Constants.Gender.Unspecified
            : MasterData.Contracts.Constants.Gender.FromKey(gender);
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
}

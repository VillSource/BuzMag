using FSH.Framework.Core.Exceptions;
using FSH.Modules.Identity.Contracts.Services;
using Mediator;
using Microsoft.EntityFrameworkCore;
using Villsource.FSH.Exceptions;
using Villsource.FSH.Modules.People.Contracts.Constants;
using Villsource.FSH.Modules.People.Contracts.v1.Persons;
using Villsource.FSH.Modules.People.Data;
using Villsource.FSH.Modules.People.Domain.Persons;
using Villsource.FSH.Modules.People.Jobs;
using Villsource.FSH.Modules.People.Services;

namespace Villsource.FSH.Modules.People.Features.v1.Persons;

internal static class PersonSnapshotHelper
{
    public static object ToProfileSnapshot(Person p) => new
    {
        p.ReferenceId,
        p.UserId,
        p.Title,
        p.FirstName,
        p.MiddleName,
        p.LastName,
        p.InternationalTitle,
        p.InternationalFirstName,
        p.InternationalMiddleName,
        p.InternationalLastName,
        p.Nickname,
        p.PrimaryWorkEmail,
        p.WorkPhone,
        p.IsActive
    };
}

public sealed class CreatePersonCommandHandler(
    PeopleDbContext dbContext,
    IUserService userService,
    IWorkforceTransactionRecorder transactionRecorder)
    : IRequestHandler<CreatePersonCommand, string>
{
    public async ValueTask<string> Handle(CreatePersonCommand request, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(request);

        if (!string.IsNullOrWhiteSpace(request.UserId))
        {
            var normUserId = request.UserId.Trim();
            var userExists = await userService.GetAsync(normUserId, cancellationToken).ConfigureAwait(false);
            if (userExists is null)
            {
                throw new NotFoundException($"Identity user '{normUserId}' was not found.");
            }

            var alreadyBound = await dbContext.Persons
                .AnyAsync(p => p.UserId == normUserId, cancellationToken)
                .ConfigureAwait(false);

            if (alreadyBound)
            {
                throw new ConflictException($"Identity user '{normUserId}' is already bound to another person.");
            }
        }

        var effectiveFrom = (request.EffectiveFromUtc ?? DateTimeOffset.UtcNow).ToUniversalTime();

        var person = Person.Create(
            title: request.Title,
            firstName: request.FirstName,
            lastName: request.LastName,
            internationalTitle: request.InternationalTitle,
            internationalFirstName: request.InternationalFirstName,
            internationalLastName: request.InternationalLastName,
            primaryWorkEmail: request.PrimaryWorkEmail,
            middleName: request.MiddleName,
            internationalMiddleName: request.InternationalMiddleName,
            nickname: request.Nickname,
            userId: request.UserId,
            personalEmail: request.PersonalEmail,
            workPhone: request.WorkPhone,
            mobilePhone: request.MobilePhone,
            avatarFileRefId: request.AvatarFileRefId,
            currentAddress: request.CurrentAddress,
            dateOfBirth: request.DateOfBirth,
            gender: request.Gender,
            nationalityCode: request.NationalityCode,
            effectiveFromUtc: effectiveFrom);

        var tx = transactionRecorder.CreateEntry(
            personId: person.Id,
            personRefId: person.ReferenceId,
            actionType: WorkforceActionType.PersonCreated,
            summary: $"Created person profile '{person.InternationalFullName}'",
            effectiveDateUtc: effectiveFrom,
            sourceChannel: request.SourceChannel,
            sourceDocumentRef: request.SourceDocumentRef,
            afterSnapshot: PersonSnapshotHelper.ToProfileSnapshot(person));

        foreach (var slice in person.NameHistory)
        {
            slice.AttachTransaction(tx.Id);
        }

        await dbContext.Persons.AddAsync(person, cancellationToken).ConfigureAwait(false);
        await dbContext.SaveChangesAsync(cancellationToken).ConfigureAwait(false);

        return person.ReferenceId;
    }
}

public sealed class UpdatePersonContactProfileCommandHandler(
    PeopleDbContext dbContext,
    IWorkforceTransactionRecorder transactionRecorder)
    : IRequestHandler<UpdatePersonContactProfileCommand, string>
{
    public async ValueTask<string> Handle(UpdatePersonContactProfileCommand request, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(request);

        var person = await dbContext.Persons
            .FirstOrDefaultAsync(p => p.ReferenceId == request.PersonRefId.Trim(), cancellationToken)
            .ConfigureAwait(false)
            ?? throw new NotFoundException($"Person '{request.PersonRefId}' was not found.");

        var before = PersonSnapshotHelper.ToProfileSnapshot(person);
        var changed = person.UpdateContactProfile(
            request.PrimaryWorkEmail,
            request.Nickname,
            request.WorkPhone,
            request.AvatarFileRefId);

        if (changed)
        {
            transactionRecorder.CreateEntry(
                personId: person.Id,
                personRefId: person.ReferenceId,
                actionType: WorkforceActionType.PersonalInfoUpdated,
                summary: "Updated contact directory profile",
                effectiveDateUtc: DateTimeOffset.UtcNow,
                reasonCode: request.Reason,
                sourceChannel: request.SourceChannel,
                sourceDocumentRef: request.SourceDocumentRef,
                beforeSnapshot: before,
                afterSnapshot: PersonSnapshotHelper.ToProfileSnapshot(person));

            await dbContext.SaveChangesAsync(cancellationToken).ConfigureAwait(false);
        }

        return person.ReferenceId;
    }
}

public sealed class ChangePersonLegalNameCommandHandler(
    PeopleDbContext dbContext,
    IWorkforceTransactionRecorder transactionRecorder,
    IPeopleEffectiveStateSyncJob syncJob)
    : IRequestHandler<ChangePersonLegalNameCommand, string>
{
    public async ValueTask<string> Handle(ChangePersonLegalNameCommand request, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(request);

        var person = await dbContext.Persons
            .Include(p => p.NameHistory)
            .FirstOrDefaultAsync(p => p.ReferenceId == request.PersonRefId.Trim(), cancellationToken)
            .ConfigureAwait(false)
            ?? throw new NotFoundException($"Person '{request.PersonRefId}' was not found.");

        var before = PersonSnapshotHelper.ToProfileSnapshot(person);
        var slice = person.ChangeLegalName(
            title: request.Title,
            firstName: request.FirstName,
            middleName: request.MiddleName,
            lastName: request.LastName,
            internationalTitle: request.InternationalTitle,
            internationalFirstName: request.InternationalFirstName,
            internationalMiddleName: request.InternationalMiddleName,
            internationalLastName: request.InternationalLastName,
            effectiveFromUtc: request.EffectiveFromUtc,
            reason: request.Reason);

        var tx = transactionRecorder.CreateEntry(
            personId: person.Id,
            personRefId: person.ReferenceId,
            actionType: WorkforceActionType.LegalNameChanged,
            summary: $"Legal name changed to '{slice.InternationalFullName}'",
            effectiveDateUtc: slice.EffectiveFrom,
            reasonCode: request.Reason,
            sourceChannel: request.SourceChannel,
            sourceDocumentRef: request.SourceDocumentRef,
            beforeSnapshot: before,
            afterSnapshot: new
            {
                NameSliceRefId = slice.ReferenceId,
                slice.Title,
                slice.FirstName,
                slice.MiddleName,
                slice.LastName,
                slice.InternationalTitle,
                slice.InternationalFirstName,
                slice.InternationalMiddleName,
                slice.InternationalLastName,
                slice.EffectiveFrom,
                slice.EffectiveTo
            });

        slice.AttachTransaction(tx.Id);

        await dbContext.SaveChangesAsync(cancellationToken).ConfigureAwait(false);
        syncJob.TryScheduleAt(slice.EffectiveFrom);

        return slice.ReferenceId;
    }
}

public sealed class UpdatePersonSensitiveProfileCommandHandler(
    PeopleDbContext dbContext,
    IWorkforceTransactionRecorder transactionRecorder)
    : IRequestHandler<UpdatePersonSensitiveProfileCommand, string>
{
    public async ValueTask<string> Handle(UpdatePersonSensitiveProfileCommand request, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(request);

        var person = await dbContext.Persons
            .FirstOrDefaultAsync(p => p.ReferenceId == request.PersonRefId.Trim(), cancellationToken)
            .ConfigureAwait(false)
            ?? throw new NotFoundException($"Person '{request.PersonRefId}' was not found.");

        var before = new { person.Gender, person.NationalityCode, HasDob = person.DateOfBirth.HasValue };
        var changed = person.UpdateSensitiveProfile(
            request.DateOfBirth,
            request.Gender,
            request.NationalityCode,
            request.PersonalEmail,
            request.MobilePhone,
            request.CurrentAddress);

        if (changed)
        {
            transactionRecorder.CreateEntry(
                personId: person.Id,
                personRefId: person.ReferenceId,
                actionType: WorkforceActionType.SensitiveProfileUpdated,
                summary: "Updated sensitive personal profile",
                effectiveDateUtc: DateTimeOffset.UtcNow,
                reasonCode: request.Reason,
                sourceChannel: request.SourceChannel,
                sourceDocumentRef: request.SourceDocumentRef,
                beforeSnapshot: before,
                afterSnapshot: new { person.Gender, person.NationalityCode, HasDob = person.DateOfBirth.HasValue });

            await dbContext.SaveChangesAsync(cancellationToken).ConfigureAwait(false);
        }

        return person.ReferenceId;
    }
}

public sealed class UpsertPersonIdentificationCommandHandler(
    PeopleDbContext dbContext,
    IWorkforceTransactionRecorder transactionRecorder)
    : IRequestHandler<UpsertPersonIdentificationCommand, string>
{
    public async ValueTask<string> Handle(UpsertPersonIdentificationCommand request, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(request);

        var person = await dbContext.Persons
            .Include(p => p.Identifications)
            .FirstOrDefaultAsync(p => p.ReferenceId == request.PersonRefId.Trim(), cancellationToken)
            .ConfigureAwait(false)
            ?? throw new NotFoundException($"Person '{request.PersonRefId}' was not found.");

        var idDoc = person.UpsertIdentification(
            request.IdentificationRefId,
            request.IdentificationType,
            request.IssuingCountryCode,
            request.DocumentNumber,
            request.IssuedDate,
            request.ExpiryDate,
            request.IsPrimary,
            request.AttachmentFileRefId);

        transactionRecorder.CreateEntry(
            personId: person.Id,
            personRefId: person.ReferenceId,
            actionType: WorkforceActionType.IdentificationUpdated,
            summary: $"Upserted identification '{idDoc.IdentificationType}' ({idDoc.IssuingCountryCode})",
            effectiveDateUtc: DateTimeOffset.UtcNow,
            reasonCode: request.Reason,
            afterSnapshot: new { idDoc.ReferenceId, idDoc.IdentificationType, idDoc.IssuingCountryCode, idDoc.ExpiryDate, idDoc.IsPrimary });

        await dbContext.SaveChangesAsync(cancellationToken).ConfigureAwait(false);
        return idDoc.ReferenceId;
    }
}

public sealed class RemovePersonIdentificationCommandHandler(
    PeopleDbContext dbContext,
    IWorkforceTransactionRecorder transactionRecorder)
    : IRequestHandler<RemovePersonIdentificationCommand, string>
{
    public async ValueTask<string> Handle(RemovePersonIdentificationCommand request, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(request);

        var person = await dbContext.Persons
            .Include(p => p.Identifications)
            .FirstOrDefaultAsync(p => p.ReferenceId == request.PersonRefId.Trim(), cancellationToken)
            .ConfigureAwait(false)
            ?? throw new NotFoundException($"Person '{request.PersonRefId}' was not found.");

        person.RemoveIdentification(request.IdentificationRefId);

        transactionRecorder.CreateEntry(
            personId: person.Id,
            personRefId: person.ReferenceId,
            actionType: WorkforceActionType.IdentificationUpdated,
            summary: $"Removed identification '{request.IdentificationRefId}'",
            effectiveDateUtc: DateTimeOffset.UtcNow,
            reasonCode: request.Reason);

        await dbContext.SaveChangesAsync(cancellationToken).ConfigureAwait(false);
        return person.ReferenceId;
    }
}

public sealed class UpsertEmergencyContactCommandHandler(
    PeopleDbContext dbContext,
    IWorkforceTransactionRecorder transactionRecorder)
    : IRequestHandler<UpsertEmergencyContactCommand, string>
{
    public async ValueTask<string> Handle(UpsertEmergencyContactCommand request, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(request);

        var person = await dbContext.Persons
            .Include(p => p.EmergencyContacts)
            .FirstOrDefaultAsync(p => p.ReferenceId == request.PersonRefId.Trim(), cancellationToken)
            .ConfigureAwait(false)
            ?? throw new NotFoundException($"Person '{request.PersonRefId}' was not found.");

        var contact = person.UpsertEmergencyContact(
            request.EmergencyContactRefId,
            request.ContactName,
            request.Relationship,
            request.PrimaryPhone,
            request.SecondaryPhone,
            request.PriorityOrder);

        transactionRecorder.CreateEntry(
            personId: person.Id,
            personRefId: person.ReferenceId,
            actionType: WorkforceActionType.EmergencyContactUpdated,
            summary: $"Upserted emergency contact '{contact.ContactName}'",
            effectiveDateUtc: DateTimeOffset.UtcNow,
            afterSnapshot: new { contact.ReferenceId, contact.Relationship, contact.PriorityOrder });

        await dbContext.SaveChangesAsync(cancellationToken).ConfigureAwait(false);
        return contact.ReferenceId;
    }
}

public sealed class RemoveEmergencyContactCommandHandler(
    PeopleDbContext dbContext,
    IWorkforceTransactionRecorder transactionRecorder)
    : IRequestHandler<RemoveEmergencyContactCommand, string>
{
    public async ValueTask<string> Handle(RemoveEmergencyContactCommand request, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(request);

        var person = await dbContext.Persons
            .Include(p => p.EmergencyContacts)
            .FirstOrDefaultAsync(p => p.ReferenceId == request.PersonRefId.Trim(), cancellationToken)
            .ConfigureAwait(false)
            ?? throw new NotFoundException($"Person '{request.PersonRefId}' was not found.");

        person.RemoveEmergencyContact(request.EmergencyContactRefId);

        transactionRecorder.CreateEntry(
            personId: person.Id,
            personRefId: person.ReferenceId,
            actionType: WorkforceActionType.EmergencyContactUpdated,
            summary: $"Removed emergency contact '{request.EmergencyContactRefId}'",
            effectiveDateUtc: DateTimeOffset.UtcNow);

        await dbContext.SaveChangesAsync(cancellationToken).ConfigureAwait(false);
        return person.ReferenceId;
    }
}

public sealed class BindPersonUserCommandHandler(
    PeopleDbContext dbContext,
    IUserService userService,
    IWorkforceTransactionRecorder transactionRecorder)
    : IRequestHandler<BindPersonUserCommand, string>
{
    public async ValueTask<string> Handle(BindPersonUserCommand request, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(request);

        var person = await dbContext.Persons
            .FirstOrDefaultAsync(p => p.ReferenceId == request.PersonRefId.Trim(), cancellationToken)
            .ConfigureAwait(false)
            ?? throw new NotFoundException($"Person '{request.PersonRefId}' was not found.");

        var normUserId = request.UserId.Trim();
        var user = await userService.GetAsync(normUserId, cancellationToken).ConfigureAwait(false);
        if (user is null)
        {
            throw new NotFoundException($"Identity user '{normUserId}' was not found.");
        }

        var collision = await dbContext.Persons
            .AnyAsync(p => p.Id != person.Id && p.UserId == normUserId, cancellationToken)
            .ConfigureAwait(false);

        if (collision)
        {
            throw new ConflictException($"Identity user '{normUserId}' is already bound to another person.");
        }

        var previousUserId = person.UserId;
        if (person.BindUser(normUserId))
        {
            transactionRecorder.CreateEntry(
                personId: person.Id,
                personRefId: person.ReferenceId,
                actionType: WorkforceActionType.UserBound,
                summary: $"Bound Identity user '{normUserId}'",
                effectiveDateUtc: DateTimeOffset.UtcNow,
                reasonCode: request.Reason,
                beforeSnapshot: new { UserId = previousUserId },
                afterSnapshot: new { UserId = person.UserId });

            await dbContext.SaveChangesAsync(cancellationToken).ConfigureAwait(false);
        }

        return person.ReferenceId;
    }
}

public sealed class UnbindPersonUserCommandHandler(
    PeopleDbContext dbContext,
    IWorkforceTransactionRecorder transactionRecorder)
    : IRequestHandler<UnbindPersonUserCommand, string>
{
    public async ValueTask<string> Handle(UnbindPersonUserCommand request, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(request);

        var person = await dbContext.Persons
            .FirstOrDefaultAsync(p => p.ReferenceId == request.PersonRefId.Trim(), cancellationToken)
            .ConfigureAwait(false)
            ?? throw new NotFoundException($"Person '{request.PersonRefId}' was not found.");

        var prev = person.UnbindUser();
        if (prev is not null)
        {
            transactionRecorder.CreateEntry(
                personId: person.Id,
                personRefId: person.ReferenceId,
                actionType: WorkforceActionType.UserUnbound,
                summary: $"Unbound Identity user '{prev}'",
                effectiveDateUtc: DateTimeOffset.UtcNow,
                reasonCode: request.Reason,
                beforeSnapshot: new { UserId = prev },
                afterSnapshot: new { UserId = (string?)null });

            await dbContext.SaveChangesAsync(cancellationToken).ConfigureAwait(false);
        }

        return person.ReferenceId;
    }
}

public sealed class ActivatePersonCommandHandler(
    PeopleDbContext dbContext,
    IWorkforceTransactionRecorder transactionRecorder)
    : IRequestHandler<ActivatePersonCommand, string>
{
    public async ValueTask<string> Handle(ActivatePersonCommand request, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(request);

        var person = await dbContext.Persons
            .FirstOrDefaultAsync(p => p.ReferenceId == request.PersonRefId.Trim(), cancellationToken)
            .ConfigureAwait(false)
            ?? throw new NotFoundException($"Person '{request.PersonRefId}' was not found.");

        if (person.Activate())
        {
            transactionRecorder.CreateEntry(
                personId: person.Id,
                personRefId: person.ReferenceId,
                actionType: WorkforceActionType.PersonStatusChanged,
                summary: "Activated person record",
                effectiveDateUtc: DateTimeOffset.UtcNow,
                reasonCode: request.Reason,
                beforeSnapshot: new { IsActive = false },
                afterSnapshot: new { IsActive = true });

            await dbContext.SaveChangesAsync(cancellationToken).ConfigureAwait(false);
        }

        return person.ReferenceId;
    }
}

public sealed class DeactivatePersonCommandHandler(
    PeopleDbContext dbContext,
    IWorkforceTransactionRecorder transactionRecorder)
    : IRequestHandler<DeactivatePersonCommand, string>
{
    public async ValueTask<string> Handle(DeactivatePersonCommand request, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(request);

        var person = await dbContext.Persons
            .FirstOrDefaultAsync(p => p.ReferenceId == request.PersonRefId.Trim(), cancellationToken)
            .ConfigureAwait(false)
            ?? throw new NotFoundException($"Person '{request.PersonRefId}' was not found.");

        var hasActiveRel = await dbContext.WorkRelationships
            .AnyAsync(w => w.PersonId == person.Id && w.IsActive, cancellationToken)
            .ConfigureAwait(false);

        if (hasActiveRel)
        {
            throw new InvalidOperationException("Cannot deactivate a person while active work relationships still exist.");
        }

        if (person.Deactivate())
        {
            transactionRecorder.CreateEntry(
                personId: person.Id,
                personRefId: person.ReferenceId,
                actionType: WorkforceActionType.PersonStatusChanged,
                summary: "Deactivated person record",
                effectiveDateUtc: DateTimeOffset.UtcNow,
                reasonCode: request.Reason,
                beforeSnapshot: new { IsActive = true },
                afterSnapshot: new { IsActive = false });

            await dbContext.SaveChangesAsync(cancellationToken).ConfigureAwait(false);
        }

        return person.ReferenceId;
    }
}

public sealed class DeletePersonCommandHandler(
    PeopleDbContext dbContext,
    IWorkforceTransactionRecorder transactionRecorder)
    : IRequestHandler<DeletePersonCommand, string>
{
    public async ValueTask<string> Handle(DeletePersonCommand request, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(request);

        var person = await dbContext.Persons
            .Include(p => p.NameHistory)
            .Include(p => p.Identifications)
            .Include(p => p.EmergencyContacts)
            .FirstOrDefaultAsync(p => p.ReferenceId == request.PersonRefId.Trim(), cancellationToken)
            .ConfigureAwait(false)
            ?? throw new NotFoundException($"Person '{request.PersonRefId}' was not found.");

        var hasAnyRelationships = await dbContext.WorkRelationships
            .AnyAsync(w => w.PersonId == person.Id && w.IsActive, cancellationToken)
            .ConfigureAwait(false);

        if (hasAnyRelationships)
        {
            throw new InvalidOperationException("Cannot delete a person while active work relationships exist.");
        }

        var before = PersonSnapshotHelper.ToProfileSnapshot(person);
        person.Delete();

        transactionRecorder.CreateEntry(
            personId: person.Id,
            personRefId: person.ReferenceId,
            actionType: WorkforceActionType.PersonStatusChanged,
            summary: "Soft-deleted person record",
            effectiveDateUtc: DateTimeOffset.UtcNow,
            reasonCode: request.Reason,
            beforeSnapshot: before,
            afterSnapshot: new { IsDeleted = true });

        await dbContext.SaveChangesAsync(cancellationToken).ConfigureAwait(false);
        return person.ReferenceId;
    }
}

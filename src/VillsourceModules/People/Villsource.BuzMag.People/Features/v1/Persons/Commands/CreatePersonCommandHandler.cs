using FSH.Modules.Identity.Contracts.Services;
using Mediator;
using Villsource.BuzMag.MasterData.Contracts.Constants;
using Villsource.BuzMag.People.Contracts.Constants;
using Villsource.BuzMag.People.Contracts.v1.Persons;
using Villsource.BuzMag.People.Data;
using Villsource.BuzMag.People.Domain.Persons;
using Villsource.BuzMag.People.Features.v1.Persons.Mappers;
using Villsource.BuzMag.People.Services;

namespace Villsource.BuzMag.People.Features.v1.Persons.Commands;

public sealed class CreatePersonCommandHandler(
    PeopleDbContext dbContext,
    IUserService userService,
    IWorkforceTransactionRecorder transactionRecorder)
    : IRequestHandler<CreatePersonCommand, string>
{
    public async ValueTask<string> Handle(CreatePersonCommand request, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(request);

        string? normUserId = null;
        if (!string.IsNullOrWhiteSpace(request.UserId))
        {
            normUserId = await PersonUserBindingGuard
                .EnsureUserCanBindAsync(dbContext, userService, request.UserId, excludingPersonId: null, cancellationToken)
                .ConfigureAwait(false);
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
            userId: normUserId,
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
            afterSnapshot: person.ToProfileSnapshot());

        foreach (var slice in person.NameHistory)
        {
            slice.AttachTransaction(tx.Id);
        }

        await dbContext.Persons.AddAsync(person, cancellationToken).ConfigureAwait(false);
        await dbContext.SaveChangesAsync(cancellationToken).ConfigureAwait(false);

        return person.ReferenceId;
    }
}

using FSH.Framework.Core.Exceptions;
using Mediator;
using Microsoft.EntityFrameworkCore;
using Villsource.FSH.Modules.People.Contracts.Constants;
using Villsource.FSH.Modules.People.Contracts.v1.Persons;
using Villsource.FSH.Modules.People.Data;
using Villsource.FSH.Modules.People.Features.v1.Persons.Mappers;
using Villsource.FSH.Modules.People.Services;

namespace Villsource.FSH.Modules.People.Features.v1.Persons.Commands;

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
            afterSnapshot: contact.ToEmergencyContactSnapshot());

        await dbContext.SaveChangesAsync(cancellationToken).ConfigureAwait(false);
        return contact.ReferenceId;
    }
}

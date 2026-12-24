using FSH.Framework.Core.Exceptions;
using Mediator;
using Microsoft.EntityFrameworkCore;
using Villsource.BuzMag.People.Contracts.Constants;
using Villsource.BuzMag.People.Contracts.v1.Persons;
using Villsource.BuzMag.People.Data;
using Villsource.BuzMag.People.Services;

namespace Villsource.BuzMag.People.Features.v1.Persons.Commands;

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

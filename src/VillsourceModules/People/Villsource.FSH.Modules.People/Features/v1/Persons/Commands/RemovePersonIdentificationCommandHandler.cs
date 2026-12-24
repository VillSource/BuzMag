using FSH.Framework.Core.Exceptions;
using Mediator;
using Microsoft.EntityFrameworkCore;
using Villsource.FSH.Modules.People.Contracts.Constants;
using Villsource.FSH.Modules.People.Contracts.v1.Persons;
using Villsource.FSH.Modules.People.Data;
using Villsource.FSH.Modules.People.Services;

namespace Villsource.FSH.Modules.People.Features.v1.Persons.Commands;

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

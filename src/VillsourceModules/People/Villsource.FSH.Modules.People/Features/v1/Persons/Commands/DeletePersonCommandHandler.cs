using FSH.Framework.Core.Exceptions;
using Mediator;
using Microsoft.EntityFrameworkCore;
using Villsource.FSH.Modules.People.Contracts.Constants;
using Villsource.FSH.Modules.People.Contracts.v1.Persons;
using Villsource.FSH.Modules.People.Data;
using Villsource.FSH.Modules.People.Features.v1.Persons.Mappers;
using Villsource.FSH.Modules.People.Services;

namespace Villsource.FSH.Modules.People.Features.v1.Persons.Commands;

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

        var before = person.ToProfileSnapshot();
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

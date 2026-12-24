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

        var pRef = request.PersonRefId.Trim();
        Guid? personId = await dbContext.Persons
            .AsNoTracking()
            .Where(p => p.ReferenceId == pRef)
            .Select(p => (Guid?)p.Id)
            .FirstOrDefaultAsync(cancellationToken)
            .ConfigureAwait(false);

        if (!personId.HasValue)
        {
            throw new NotFoundException($"Person '{request.PersonRefId}' was not found.");
        }

        var hasActiveRelationships = await dbContext.WorkRelationships
            .AnyAsync(w => w.PersonId == personId.Value && w.IsActive, cancellationToken)
            .ConfigureAwait(false);

        if (hasActiveRelationships)
        {
            throw new InvalidOperationException("Cannot delete a person while active work relationships exist.");
        }

        var person = await dbContext.Persons
            .Include(p => p.NameHistory)
            .Include(p => p.Identifications)
            .Include(p => p.EmergencyContacts)
            .AsSplitQuery()
            .FirstOrDefaultAsync(p => p.Id == personId.Value, cancellationToken)
            .ConfigureAwait(false)
            ?? throw new NotFoundException($"Person '{request.PersonRefId}' was not found.");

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

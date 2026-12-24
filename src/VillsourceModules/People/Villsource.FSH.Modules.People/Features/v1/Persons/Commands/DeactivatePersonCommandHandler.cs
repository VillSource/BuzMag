using FSH.Framework.Core.Exceptions;
using Mediator;
using Microsoft.EntityFrameworkCore;
using Villsource.FSH.Modules.People.Contracts.Constants;
using Villsource.FSH.Modules.People.Contracts.v1.Persons;
using Villsource.FSH.Modules.People.Data;
using Villsource.FSH.Modules.People.Services;

namespace Villsource.FSH.Modules.People.Features.v1.Persons.Commands;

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

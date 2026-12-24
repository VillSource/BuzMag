using FSH.Framework.Core.Exceptions;
using Mediator;
using Microsoft.EntityFrameworkCore;
using Villsource.BuzMag.People.Contracts.Constants;
using Villsource.BuzMag.People.Contracts.v1.Persons;
using Villsource.BuzMag.People.Data;
using Villsource.BuzMag.People.Services;

namespace Villsource.BuzMag.People.Features.v1.Persons.Commands;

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

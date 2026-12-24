using FSH.Framework.Core.Exceptions;
using Mediator;
using Microsoft.EntityFrameworkCore;
using Villsource.FSH.Modules.People.Contracts.Constants;
using Villsource.FSH.Modules.People.Contracts.v1.Persons;
using Villsource.FSH.Modules.People.Data;
using Villsource.FSH.Modules.People.Features.v1.Persons.Mappers;
using Villsource.FSH.Modules.People.Jobs;
using Villsource.FSH.Modules.People.Services;

namespace Villsource.FSH.Modules.People.Features.v1.Persons.Commands;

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

        var before = person.ToProfileSnapshot();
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
            afterSnapshot: slice.ToLegalNameSnapshot());

        slice.AttachTransaction(tx.Id);

        await dbContext.SaveChangesAsync(cancellationToken).ConfigureAwait(false);
        syncJob.TryScheduleAt(slice.EffectiveFrom);

        return slice.ReferenceId;
    }
}

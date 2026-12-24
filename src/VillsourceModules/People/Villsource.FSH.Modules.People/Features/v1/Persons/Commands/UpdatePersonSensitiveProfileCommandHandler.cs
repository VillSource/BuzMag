using FSH.Framework.Core.Exceptions;
using Mediator;
using Microsoft.EntityFrameworkCore;
using Villsource.FSH.Modules.People.Contracts.Constants;
using Villsource.FSH.Modules.People.Contracts.v1.Persons;
using Villsource.FSH.Modules.People.Data;
using Villsource.FSH.Modules.People.Features.v1.Persons.Mappers;
using Villsource.FSH.Modules.People.Services;

namespace Villsource.FSH.Modules.People.Features.v1.Persons.Commands;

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

        var before = person.ToSensitiveSnapshot();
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
                afterSnapshot: person.ToSensitiveSnapshot());

            await dbContext.SaveChangesAsync(cancellationToken).ConfigureAwait(false);
        }

        return person.ReferenceId;
    }
}

using FSH.Framework.Core.Exceptions;
using Mediator;
using Microsoft.EntityFrameworkCore;
using Villsource.BuzMag.MasterData.Contracts.Constants;
using Villsource.BuzMag.People.Contracts.Constants;
using Villsource.BuzMag.People.Contracts.v1.Persons;
using Villsource.BuzMag.People.Data;
using Villsource.BuzMag.People.Features.v1.Persons.Mappers;
using Villsource.BuzMag.People.Services;

namespace Villsource.BuzMag.People.Features.v1.Persons.Commands;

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

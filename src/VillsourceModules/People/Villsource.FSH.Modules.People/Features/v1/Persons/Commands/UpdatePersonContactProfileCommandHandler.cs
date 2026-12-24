using FSH.Framework.Core.Exceptions;
using Mediator;
using Microsoft.EntityFrameworkCore;
using Villsource.FSH.Modules.People.Contracts.Constants;
using Villsource.FSH.Modules.People.Contracts.v1.Persons;
using Villsource.FSH.Modules.People.Data;
using Villsource.FSH.Modules.People.Features.v1.Persons.Mappers;
using Villsource.FSH.Modules.People.Services;

namespace Villsource.FSH.Modules.People.Features.v1.Persons.Commands;

public sealed class UpdatePersonContactProfileCommandHandler(
    PeopleDbContext dbContext,
    IWorkforceTransactionRecorder transactionRecorder)
    : IRequestHandler<UpdatePersonContactProfileCommand, string>
{
    public async ValueTask<string> Handle(UpdatePersonContactProfileCommand request, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(request);

        var person = await dbContext.Persons
            .FirstOrDefaultAsync(p => p.ReferenceId == request.PersonRefId.Trim(), cancellationToken)
            .ConfigureAwait(false)
            ?? throw new NotFoundException($"Person '{request.PersonRefId}' was not found.");

        var before = person.ToProfileSnapshot();
        var changed = person.UpdateContactProfile(
            request.PrimaryWorkEmail,
            request.Nickname,
            request.WorkPhone,
            request.AvatarFileRefId);

        if (changed)
        {
            transactionRecorder.CreateEntry(
                personId: person.Id,
                personRefId: person.ReferenceId,
                actionType: WorkforceActionType.PersonalInfoUpdated,
                summary: "Updated contact directory profile",
                effectiveDateUtc: DateTimeOffset.UtcNow,
                reasonCode: request.Reason,
                sourceChannel: request.SourceChannel,
                sourceDocumentRef: request.SourceDocumentRef,
                beforeSnapshot: before,
                afterSnapshot: person.ToProfileSnapshot());

            await dbContext.SaveChangesAsync(cancellationToken).ConfigureAwait(false);
        }

        return person.ReferenceId;
    }
}

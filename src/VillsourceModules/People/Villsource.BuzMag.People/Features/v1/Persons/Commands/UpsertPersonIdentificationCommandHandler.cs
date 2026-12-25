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

public sealed class UpsertPersonIdentificationCommandHandler(
    PeopleDbContext dbContext,
    IWorkforceTransactionRecorder transactionRecorder)
    : IRequestHandler<UpsertPersonIdentificationCommand, string>
{
    public async ValueTask<string> Handle(UpsertPersonIdentificationCommand request, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(request);

        var person = await dbContext.Persons
            .Include(p => p.Identifications)
            .FirstOrDefaultAsync(p => p.ReferenceId == request.PersonRefId.Trim(), cancellationToken)
            .ConfigureAwait(false)
            ?? throw new NotFoundException($"Person '{request.PersonRefId}' was not found.");

        var idDoc = person.UpsertIdentification(
            request.IdentificationRefId,
            request.IdentificationType,
            request.IssuingCountryCode,
            request.DocumentNumber,
            request.IssuedDate,
            request.ExpiryDate,
            request.IsPrimary,
            request.AttachmentFileRefId);

        transactionRecorder.CreateEntry(
            personId: person.Id,
            personRefId: person.ReferenceId,
            actionType: WorkforceActionType.IdentificationUpdated,
            summary: $"Upserted identification '{idDoc.IdentificationType}' ({idDoc.IssuingCountryCode})",
            effectiveDateUtc: DateTimeOffset.UtcNow,
            reasonCode: request.Reason,
            afterSnapshot: idDoc.ToIdentificationSnapshot());

        await dbContext.SaveChangesAsync(cancellationToken).ConfigureAwait(false);
        return idDoc.ReferenceId;
    }
}

using Mediator;
using Microsoft.EntityFrameworkCore;
using Villsource.FSH.Modules.People.Contracts.Constants;
using Villsource.FSH.Modules.People.Contracts.v1.WorkRelationships;
using Villsource.FSH.Modules.People.Data;
using Villsource.FSH.Modules.People.Features.v1.WorkRelationships.Mappers;
using Villsource.FSH.Modules.People.Services;

namespace Villsource.FSH.Modules.People.Features.v1.WorkRelationships.Commands;

public sealed class CancelPreHireCommandHandler(
    PeopleDbContext dbContext,
    IWorkRelationshipAggregateLoader aggregateLoader,
    IWorkforceTransactionRecorder transactionRecorder)
    : IRequestHandler<CancelPreHireCommand, string>
{
    public async ValueTask<string> Handle(CancelPreHireCommand request, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(request);
        var wr = await aggregateLoader
            .RequireByRefIdAsync(request.WorkRelationshipRefId, WorkRelationshipLoadInclude.All, cancellationToken)
            .ConfigureAwait(false);

        var before = wr.ToSnapshot();
        wr.CancelPreHire(wr.Person!.ReferenceId, request.Reason);

        var scheduledKey = TransactionLifecycleState.Scheduled.Key;
        var scheduledTxs = await dbContext.WorkforceTransactions
            .Where(t => t.WorkRelationshipId == wr.Id && t.LifecycleState == scheduledKey)
            .ToListAsync(cancellationToken)
            .ConfigureAwait(false);

        foreach (var stx in scheduledTxs)
        {
            stx.MarkCancelled();
        }

        transactionRecorder.CreateEntry(
            personId: wr.PersonId,
            personRefId: wr.Person.ReferenceId,
            actionType: WorkforceActionType.PreHireCancelled,
            summary: $"Cancelled pre-hire for worker '{wr.WorkerCode}'",
            effectiveDateUtc: DateTimeOffset.UtcNow,
            workRelationshipId: wr.Id,
            workRelationshipRefId: wr.ReferenceId,
            legalEntityRefId: wr.LegalEntityRefId,
            reasonCode: request.Reason,
            sourceChannel: request.SourceChannel,
            sourceDocumentRef: request.SourceDocumentRef,
            beforeSnapshot: before,
            afterSnapshot: wr.ToSnapshot());

        await dbContext.SaveChangesAsync(cancellationToken).ConfigureAwait(false);
        return wr.ReferenceId;
    }
}

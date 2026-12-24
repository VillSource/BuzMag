using Mediator;
using Villsource.BuzMag.People.Contracts.Constants;
using Villsource.BuzMag.People.Contracts.v1.WorkRelationships;
using Villsource.BuzMag.People.Data;
using Villsource.BuzMag.People.Features.v1.WorkRelationships.Mappers;
using Villsource.BuzMag.People.Jobs;
using Villsource.BuzMag.People.Services;

namespace Villsource.BuzMag.People.Features.v1.WorkRelationships.Commands;

public sealed class TerminateWorkerCommandHandler(
    PeopleDbContext dbContext,
    IWorkRelationshipAggregateLoader aggregateLoader,
    IWorkforceTransactionRecorder transactionRecorder,
    IPeopleEffectiveStateSyncJob syncJob)
    : IRequestHandler<TerminateWorkerCommand, string>
{
    public async ValueTask<string> Handle(TerminateWorkerCommand request, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(request);
        var wr = await aggregateLoader
            .RequireByRefIdAsync(request.WorkRelationshipRefId, WorkRelationshipLoadInclude.All, cancellationToken)
            .ConfigureAwait(false);

        var before = wr.ToSnapshot();
        var slice = wr.Terminate(
            personRefId: wr.Person!.ReferenceId,
            userId: wr.Person.UserId,
            terminationDateUtc: request.TerminationDateUtc,
            terminationCategory: request.TerminationCategory,
            reason: request.Reason,
            isEligibleForRehire: request.IsEligibleForRehire);

        var tx = transactionRecorder.CreateEntry(
            personId: wr.PersonId,
            personRefId: wr.Person.ReferenceId,
            actionType: WorkforceActionType.Terminated,
            summary: $"Terminated worker '{wr.WorkerCode}' ({wr.TerminationCategory})",
            effectiveDateUtc: slice.EffectiveFrom,
            workRelationshipId: wr.Id,
            workRelationshipRefId: wr.ReferenceId,
            legalEntityRefId: wr.LegalEntityRefId,
            reasonCode: request.TerminationCategory,
            notes: request.Reason,
            sourceChannel: request.SourceChannel,
            sourceDocumentRef: request.SourceDocumentRef,
            approvedByUserId: request.ApprovedByUserId,
            beforeSnapshot: before,
            afterSnapshot: wr.ToSnapshot());

        slice.AttachTransaction(tx.Id);
        await dbContext.SaveChangesAsync(cancellationToken).ConfigureAwait(false);
        syncJob.TryScheduleAt(slice.EffectiveFrom);
        return wr.ReferenceId;
    }
}

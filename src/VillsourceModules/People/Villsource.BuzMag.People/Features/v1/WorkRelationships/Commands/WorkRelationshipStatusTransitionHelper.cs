using Villsource.BuzMag.People.Contracts.Constants;
using Villsource.BuzMag.People.Data;
using Villsource.BuzMag.People.Domain.WorkRelationships;
using Villsource.BuzMag.People.Features.v1.WorkRelationships.Mappers;
using Villsource.BuzMag.People.Jobs;
using Villsource.BuzMag.People.Services;

namespace Villsource.BuzMag.People.Features.v1.WorkRelationships.Commands;

internal static class WorkRelationshipStatusTransitionHelper
{
    public static async Task<string> ExecuteAsync(
        PeopleDbContext dbContext,
        IWorkRelationshipAggregateLoader aggregateLoader,
        IWorkforceTransactionRecorder transactionRecorder,
        IPeopleEffectiveStateSyncJob syncJob,
        string workRelationshipRefId,
        WorkforceActionType actionType,
        Func<WorkRelationship, WorkRelationshipPeriod> transition,
        Func<WorkRelationship, string> summaryFactory,
        string? reason,
        string? sourceChannel,
        string? sourceDocumentRef,
        string? approvedByUserId,
        CancellationToken cancellationToken)
    {
        var wr = await aggregateLoader
            .RequireByRefIdAsync(workRelationshipRefId, WorkRelationshipLoadInclude.Periods, cancellationToken)
            .ConfigureAwait(false);

        var before = wr.ToSnapshot();
        var slice = transition(wr);

        var tx = transactionRecorder.CreateEntry(
            personId: wr.PersonId,
            personRefId: wr.Person!.ReferenceId,
            actionType: actionType,
            summary: summaryFactory(wr),
            effectiveDateUtc: slice.EffectiveFrom,
            workRelationshipId: wr.Id,
            workRelationshipRefId: wr.ReferenceId,
            legalEntityRefId: wr.LegalEntityRefId,
            reasonCode: reason,
            sourceChannel: sourceChannel,
            sourceDocumentRef: sourceDocumentRef,
            approvedByUserId: approvedByUserId,
            beforeSnapshot: before,
            afterSnapshot: wr.ToSnapshot());

        slice.AttachTransaction(tx.Id);
        await dbContext.SaveChangesAsync(cancellationToken).ConfigureAwait(false);
        syncJob.TryScheduleAt(slice.EffectiveFrom);
        return wr.ReferenceId;
    }
}

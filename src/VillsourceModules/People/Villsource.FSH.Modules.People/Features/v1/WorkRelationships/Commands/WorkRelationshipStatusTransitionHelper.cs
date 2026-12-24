using Villsource.FSH.Modules.People.Contracts.Constants;
using Villsource.FSH.Modules.People.Data;
using Villsource.FSH.Modules.People.Domain.WorkRelationships;
using Villsource.FSH.Modules.People.Features.v1.WorkRelationships.Mappers;
using Villsource.FSH.Modules.People.Jobs;
using Villsource.FSH.Modules.People.Services;

namespace Villsource.FSH.Modules.People.Features.v1.WorkRelationships.Commands;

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

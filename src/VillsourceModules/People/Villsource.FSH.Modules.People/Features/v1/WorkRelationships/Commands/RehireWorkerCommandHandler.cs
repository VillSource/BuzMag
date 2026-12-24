using Mediator;
using Villsource.FSH.Modules.People.Contracts.Constants;
using Villsource.FSH.Modules.People.Contracts.v1.WorkRelationships;
using Villsource.FSH.Modules.People.Data;
using Villsource.FSH.Modules.People.Features.v1.WorkRelationships.Mappers;
using Villsource.FSH.Modules.People.Jobs;
using Villsource.FSH.Modules.People.Services;

namespace Villsource.FSH.Modules.People.Features.v1.WorkRelationships.Commands;

public sealed class RehireWorkerCommandHandler(
    PeopleDbContext dbContext,
    IWorkRelationshipAggregateLoader aggregateLoader,
    IOrganizationReferenceValidator orgValidator,
    IWorkforceTransactionRecorder transactionRecorder,
    IPeopleEffectiveStateSyncJob syncJob)
    : IRequestHandler<RehireWorkerCommand, string>
{
    public async ValueTask<string> Handle(RehireWorkerCommand request, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(request);

        var includes = request.InitialPrimaryPosition is not null
            ? WorkRelationshipLoadInclude.Periods | WorkRelationshipLoadInclude.PositionAssignments
            : WorkRelationshipLoadInclude.Periods;

        var wr = await aggregateLoader
            .RequireByRefIdAsync(request.WorkRelationshipRefId, includes, cancellationToken)
            .ConfigureAwait(false);

        var before = wr.ToSnapshot();
        var slice = wr.Rehire(
            personRefId: wr.Person!.ReferenceId,
            engagementCategory: request.EngagementCategory,
            rehireDateUtc: request.RehireDateUtc,
            hasProbation: request.HasProbation,
            probationEndDateUtc: request.ProbationEndDateUtc,
            expectedEndDateUtc: request.ExpectedEndDateUtc,
            noticePeriodDays: request.NoticePeriodDays,
            reason: request.Reason);

        if (request.InitialPrimaryPosition is not null)
        {
            var legalEntity = await orgValidator
                .RequireLegalEntityAsync(wr.LegalEntityRefId, cancellationToken)
                .ConfigureAwait(false);

            await InitialPositionSeedingHelper
                .AssignInitialPrimaryPositionAsync(
                    wr,
                    wr.Person.ReferenceId,
                    legalEntity,
                    request.InitialPrimaryPosition,
                    request.Reason ?? "Rehire seat",
                    orgValidator,
                    cancellationToken)
                .ConfigureAwait(false);
        }

        var tx = transactionRecorder.CreateEntry(
            personId: wr.PersonId,
            personRefId: wr.Person.ReferenceId,
            actionType: WorkforceActionType.Rehire,
            summary: $"Rehired worker '{wr.WorkerCode}' (OriginalHireDate preserved: {wr.OriginalHireDate:yyyy-MM-dd})",
            effectiveDateUtc: slice.EffectiveFrom,
            workRelationshipId: wr.Id,
            workRelationshipRefId: wr.ReferenceId,
            legalEntityRefId: wr.LegalEntityRefId,
            reasonCode: request.Reason,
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

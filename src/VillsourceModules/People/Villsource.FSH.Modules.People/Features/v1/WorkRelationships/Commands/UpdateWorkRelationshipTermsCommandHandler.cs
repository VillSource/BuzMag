using Mediator;
using Villsource.FSH.Modules.People.Contracts.Constants;
using Villsource.FSH.Modules.People.Contracts.v1.WorkRelationships;
using Villsource.FSH.Modules.People.Data;
using Villsource.FSH.Modules.People.Features.v1.WorkRelationships.Mappers;
using Villsource.FSH.Modules.People.Jobs;
using Villsource.FSH.Modules.People.Services;

namespace Villsource.FSH.Modules.People.Features.v1.WorkRelationships.Commands;

public sealed class UpdateWorkRelationshipTermsCommandHandler(
    PeopleDbContext dbContext,
    IWorkRelationshipAggregateLoader aggregateLoader,
    IWorkforceTransactionRecorder transactionRecorder,
    IPeopleEffectiveStateSyncJob syncJob)
    : IRequestHandler<UpdateWorkRelationshipTermsCommand, string>
{
    public async ValueTask<string> Handle(UpdateWorkRelationshipTermsCommand request, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(request);
        var wr = await aggregateLoader
            .RequireByRefIdAsync(request.WorkRelationshipRefId, WorkRelationshipLoadInclude.Periods, cancellationToken)
            .ConfigureAwait(false);

        var before = wr.ToSnapshot();
        if (wr.UpdateTerms(
                request.EngagementCategory,
                request.EffectiveDateUtc,
                request.ExpectedEndDateUtc,
                request.NoticePeriodDays,
                request.AgencyVendorRefId,
                request.IsPrimaryRelationship,
                request.Reason))
        {
            transactionRecorder.CreateEntry(
                personId: wr.PersonId,
                personRefId: wr.Person!.ReferenceId,
                actionType: WorkforceActionType.TermsUpdated,
                summary: $"Updated engagement terms for worker '{wr.WorkerCode}'",
                effectiveDateUtc: request.EffectiveDateUtc.ToUniversalTime(),
                workRelationshipId: wr.Id,
                workRelationshipRefId: wr.ReferenceId,
                legalEntityRefId: wr.LegalEntityRefId,
                reasonCode: request.Reason,
                sourceChannel: request.SourceChannel,
                sourceDocumentRef: request.SourceDocumentRef,
                beforeSnapshot: before,
                afterSnapshot: wr.ToSnapshot());

            await dbContext.SaveChangesAsync(cancellationToken).ConfigureAwait(false);
            syncJob.TryScheduleAt(request.EffectiveDateUtc);
        }

        return wr.ReferenceId;
    }
}

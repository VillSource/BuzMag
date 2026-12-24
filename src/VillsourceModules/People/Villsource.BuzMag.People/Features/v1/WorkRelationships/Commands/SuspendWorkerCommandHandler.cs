using Mediator;
using Villsource.BuzMag.People.Contracts.Constants;
using Villsource.BuzMag.People.Contracts.v1.WorkRelationships;
using Villsource.BuzMag.People.Data;
using Villsource.BuzMag.People.Jobs;
using Villsource.BuzMag.People.Services;

namespace Villsource.BuzMag.People.Features.v1.WorkRelationships.Commands;

public sealed class SuspendWorkerCommandHandler(
    PeopleDbContext dbContext,
    IWorkRelationshipAggregateLoader aggregateLoader,
    IWorkforceTransactionRecorder transactionRecorder,
    IPeopleEffectiveStateSyncJob syncJob)
    : IRequestHandler<SuspendWorkerCommand, string>
{
    public async ValueTask<string> Handle(SuspendWorkerCommand request, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(request);
        return await WorkRelationshipStatusTransitionHelper.ExecuteAsync(
            dbContext,
            aggregateLoader,
            transactionRecorder,
            syncJob,
            request.WorkRelationshipRefId,
            WorkforceActionType.Suspended,
            wr => wr.Suspend(wr.Person!.ReferenceId, request.EffectiveDateUtc, request.Reason),
            wr => $"Suspended worker '{wr.WorkerCode}'",
            request.Reason,
            request.SourceChannel,
            request.SourceDocumentRef,
            request.ApprovedByUserId,
            cancellationToken).ConfigureAwait(false);
    }
}

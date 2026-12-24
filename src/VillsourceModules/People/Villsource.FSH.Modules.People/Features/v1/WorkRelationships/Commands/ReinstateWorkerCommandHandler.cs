using Mediator;
using Villsource.FSH.Modules.People.Contracts.Constants;
using Villsource.FSH.Modules.People.Contracts.v1.WorkRelationships;
using Villsource.FSH.Modules.People.Data;
using Villsource.FSH.Modules.People.Jobs;
using Villsource.FSH.Modules.People.Services;

namespace Villsource.FSH.Modules.People.Features.v1.WorkRelationships.Commands;

public sealed class ReinstateWorkerCommandHandler(
    PeopleDbContext dbContext,
    IWorkRelationshipAggregateLoader aggregateLoader,
    IWorkforceTransactionRecorder transactionRecorder,
    IPeopleEffectiveStateSyncJob syncJob)
    : IRequestHandler<ReinstateWorkerCommand, string>
{
    public async ValueTask<string> Handle(ReinstateWorkerCommand request, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(request);
        return await WorkRelationshipStatusTransitionHelper.ExecuteAsync(
            dbContext,
            aggregateLoader,
            transactionRecorder,
            syncJob,
            request.WorkRelationshipRefId,
            WorkforceActionType.Reinstated,
            wr => wr.Reinstate(wr.Person!.ReferenceId, request.EffectiveDateUtc, request.Reason),
            wr => $"Reinstated worker '{wr.WorkerCode}'",
            request.Reason,
            request.SourceChannel,
            request.SourceDocumentRef,
            request.ApprovedByUserId,
            cancellationToken).ConfigureAwait(false);
    }
}

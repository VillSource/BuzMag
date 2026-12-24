using Mediator;
using Villsource.FSH.Modules.People.Contracts.Constants;
using Villsource.FSH.Modules.People.Contracts.v1.WorkRelationships;
using Villsource.FSH.Modules.People.Data;
using Villsource.FSH.Modules.People.Jobs;
using Villsource.FSH.Modules.People.Services;

namespace Villsource.FSH.Modules.People.Features.v1.WorkRelationships.Commands;

public sealed class StartLeaveOfAbsenceCommandHandler(
    PeopleDbContext dbContext,
    IWorkRelationshipAggregateLoader aggregateLoader,
    IWorkforceTransactionRecorder transactionRecorder,
    IPeopleEffectiveStateSyncJob syncJob)
    : IRequestHandler<StartLeaveOfAbsenceCommand, string>
{
    public async ValueTask<string> Handle(StartLeaveOfAbsenceCommand request, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(request);
        return await WorkRelationshipStatusTransitionHelper.ExecuteAsync(
            dbContext,
            aggregateLoader,
            transactionRecorder,
            syncJob,
            request.WorkRelationshipRefId,
            WorkforceActionType.LeaveStarted,
            wr => wr.StartLeaveOfAbsence(wr.Person!.ReferenceId, request.EffectiveDateUtc, request.Reason),
            wr => $"Started Leave of Absence for worker '{wr.WorkerCode}'",
            request.Reason,
            request.SourceChannel,
            request.SourceDocumentRef,
            request.ApprovedByUserId,
            cancellationToken).ConfigureAwait(false);
    }
}

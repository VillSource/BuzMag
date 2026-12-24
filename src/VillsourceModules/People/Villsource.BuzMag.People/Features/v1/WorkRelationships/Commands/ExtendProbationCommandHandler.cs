using Mediator;
using Villsource.BuzMag.People.Contracts.Constants;
using Villsource.BuzMag.People.Contracts.v1.WorkRelationships;
using Villsource.BuzMag.People.Data;
using Villsource.BuzMag.People.Features.v1.WorkRelationships.Mappers;
using Villsource.BuzMag.People.Services;

namespace Villsource.BuzMag.People.Features.v1.WorkRelationships.Commands;

public sealed class ExtendProbationCommandHandler(
    PeopleDbContext dbContext,
    IWorkRelationshipAggregateLoader aggregateLoader,
    IWorkforceTransactionRecorder transactionRecorder)
    : IRequestHandler<ExtendProbationCommand, string>
{
    public async ValueTask<string> Handle(ExtendProbationCommand request, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(request);
        var wr = await aggregateLoader
            .RequireByRefIdAsync(request.WorkRelationshipRefId, WorkRelationshipLoadInclude.None, cancellationToken)
            .ConfigureAwait(false);

        var before = wr.ToSnapshot();
        wr.ExtendProbation(request.NewProbationEndDateUtc);

        transactionRecorder.CreateEntry(
            personId: wr.PersonId,
            personRefId: wr.Person!.ReferenceId,
            actionType: WorkforceActionType.ProbationExtended,
            summary: $"Extended probation end date to '{wr.ProbationEndDate:yyyy-MM-dd}' for worker '{wr.WorkerCode}'",
            effectiveDateUtc: DateTimeOffset.UtcNow,
            workRelationshipId: wr.Id,
            workRelationshipRefId: wr.ReferenceId,
            legalEntityRefId: wr.LegalEntityRefId,
            reasonCode: request.Reason,
            sourceChannel: request.SourceChannel,
            sourceDocumentRef: request.SourceDocumentRef,
            approvedByUserId: request.ApprovedByUserId,
            beforeSnapshot: before,
            afterSnapshot: wr.ToSnapshot());

        await dbContext.SaveChangesAsync(cancellationToken).ConfigureAwait(false);
        return wr.ReferenceId;
    }
}

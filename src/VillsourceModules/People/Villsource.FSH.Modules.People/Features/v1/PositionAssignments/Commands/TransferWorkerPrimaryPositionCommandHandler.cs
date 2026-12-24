using Mediator;
using Villsource.FSH.Modules.People.Contracts.Constants;
using Villsource.FSH.Modules.People.Contracts.v1.PositionAssignments;
using Villsource.FSH.Modules.People.Data;
using Villsource.FSH.Modules.People.Features.v1.PositionAssignments.Mappers;
using Villsource.FSH.Modules.People.Jobs;
using Villsource.FSH.Modules.People.Services;

namespace Villsource.FSH.Modules.People.Features.v1.PositionAssignments.Commands;

public sealed class TransferWorkerPrimaryPositionCommandHandler(
    PeopleDbContext dbContext,
    IWorkRelationshipAggregateLoader aggregateLoader,
    IOrganizationReferenceValidator orgValidator,
    IWorkforceTransactionRecorder transactionRecorder,
    IPeopleEffectiveStateSyncJob syncJob)
    : IRequestHandler<TransferWorkerPrimaryPositionCommand, string>
{
    public async ValueTask<string> Handle(TransferWorkerPrimaryPositionCommand request, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(request);

        var wr = await aggregateLoader
            .RequireByRefIdAsync(request.WorkRelationshipRefId, WorkRelationshipLoadInclude.PositionAssignments, cancellationToken)
            .ConfigureAwait(false);

        var legalEntity = await orgValidator
            .RequireLegalEntityAsync(wr.LegalEntityRefId, cancellationToken)
            .ConfigureAwait(false);

        var pos = await orgValidator
            .RequireActivePositionInLegalEntityAsync(request.NewPositionRefId, legalEntity.RefId, cancellationToken)
            .ConfigureAwait(false);

        await orgValidator
            .ValidateOptionalTaxBranchInLegalEntityAsync(legalEntity, request.WorkLocationTaxBranchRefId)
            .ConfigureAwait(false);

        var (closedPrev, newPrimary) = wr.TransferPrimaryPosition(
            personRefId: wr.Person!.ReferenceId,
            newOrgUnitRefId: pos.OrgUnitRefId!,
            newPositionRefId: pos.RefId,
            newPositionCode: pos.Code,
            newPositionTitle: pos.InternationalTitle,
            effectiveDateUtc: request.EffectiveDateUtc,
            ftePercentage: request.FtePercentage,
            newDefaultCostCenterRefId: pos.CostCenter?.RefId,
            workLocationTaxBranchRefId: request.WorkLocationTaxBranchRefId ?? pos.WorkLocationTaxBranchRefId,
            reason: request.Reason);

        var actionType = request.IsPromotion ? WorkforceActionType.Promotion : WorkforceActionType.Transfer;
        var summaryPrefix = request.IsPromotion ? "Promoted" : "Transferred";
        var fromLabel = closedPrev is null ? "unassigned" : closedPrev.PositionCode;

        var tx = transactionRecorder.CreateEntry(
            personId: wr.PersonId,
            personRefId: wr.Person.ReferenceId,
            actionType: actionType,
            summary: $"{summaryPrefix} primary seat from '{fromLabel}' to '{newPrimary.PositionCode}'",
            effectiveDateUtc: newPrimary.EffectiveFrom,
            workRelationshipId: wr.Id,
            workRelationshipRefId: wr.ReferenceId,
            legalEntityRefId: wr.LegalEntityRefId,
            reasonCode: request.Reason,
            sourceChannel: request.SourceChannel,
            sourceDocumentRef: request.SourceDocumentRef,
            approvedByUserId: request.ApprovedByUserId,
            beforeSnapshot: closedPrev?.ToSnapshot(),
            afterSnapshot: newPrimary.ToSnapshot());

        newPrimary.AttachTransaction(tx.Id);

        await dbContext.SaveChangesAsync(cancellationToken).ConfigureAwait(false);
        syncJob.TryScheduleAt(newPrimary.EffectiveFrom);
        return newPrimary.ReferenceId;
    }
}

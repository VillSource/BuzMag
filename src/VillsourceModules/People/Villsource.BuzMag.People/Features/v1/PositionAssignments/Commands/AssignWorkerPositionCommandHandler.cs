using Mediator;
using Villsource.BuzMag.People.Contracts.Constants;
using Villsource.BuzMag.People.Contracts.v1.PositionAssignments;
using Villsource.BuzMag.People.Data;
using Villsource.BuzMag.People.Features.v1.PositionAssignments.Mappers;
using Villsource.BuzMag.People.Jobs;
using Villsource.BuzMag.People.Services;

namespace Villsource.BuzMag.People.Features.v1.PositionAssignments.Commands;

public sealed class AssignWorkerPositionCommandHandler(
    PeopleDbContext dbContext,
    IWorkRelationshipAggregateLoader aggregateLoader,
    IOrganizationReferenceValidator orgValidator,
    IWorkforceTransactionRecorder transactionRecorder,
    IPeopleEffectiveStateSyncJob syncJob)
    : IRequestHandler<AssignWorkerPositionCommand, string>
{
    public async ValueTask<string> Handle(AssignWorkerPositionCommand request, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(request);

        var wr = await aggregateLoader
            .RequireByRefIdAsync(request.WorkRelationshipRefId, WorkRelationshipLoadInclude.PositionAssignments, cancellationToken)
            .ConfigureAwait(false);

        var legalEntity = await orgValidator
            .RequireLegalEntityAsync(wr.LegalEntityRefId, cancellationToken)
            .ConfigureAwait(false);

        var pos = await orgValidator
            .RequireActivePositionInLegalEntityAsync(request.PositionRefId, legalEntity.RefId, cancellationToken)
            .ConfigureAwait(false);

        await orgValidator
            .ValidateOptionalTaxBranchInLegalEntityAsync(legalEntity, request.WorkLocationTaxBranchRefId)
            .ConfigureAwait(false);

        var assignment = wr.AssignPosition(
            personRefId: wr.Person!.ReferenceId,
            orgUnitRefId: pos.OrgUnitRefId!,
            positionRefId: pos.RefId,
            positionCode: pos.Code,
            positionTitle: pos.InternationalTitle,
            assignmentType: request.AssignmentType,
            isPrimary: request.IsPrimary,
            effectiveFromUtc: request.EffectiveFromUtc,
            effectiveToUtc: request.EffectiveToUtc,
            ftePercentage: request.FtePercentage,
            defaultCostCenterRefId: pos.CostCenter?.RefId,
            workLocationTaxBranchRefId: request.WorkLocationTaxBranchRefId ?? pos.WorkLocationTaxBranchRefId,
            reason: request.Reason);

        var actionType = assignment.AssignmentType == PositionAssignmentType.Acting.Key
            ? WorkforceActionType.ActingAssigned
            : WorkforceActionType.PositionAssigned;

        var tx = transactionRecorder.CreateEntry(
            personId: wr.PersonId,
            personRefId: wr.Person.ReferenceId,
            actionType: actionType,
            summary: $"Assigned '{assignment.AssignmentType}' seat '{pos.Code}' ({pos.InternationalTitle})",
            effectiveDateUtc: assignment.EffectiveFrom,
            workRelationshipId: wr.Id,
            workRelationshipRefId: wr.ReferenceId,
            legalEntityRefId: wr.LegalEntityRefId,
            reasonCode: request.Reason,
            sourceChannel: request.SourceChannel,
            sourceDocumentRef: request.SourceDocumentRef,
            approvedByUserId: request.ApprovedByUserId,
            afterSnapshot: assignment.ToSnapshot());

        assignment.AttachTransaction(tx.Id);

        await dbContext.SaveChangesAsync(cancellationToken).ConfigureAwait(false);
        syncJob.TryScheduleAt(assignment.EffectiveFrom);
        return assignment.ReferenceId;
    }
}

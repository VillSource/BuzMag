using Mediator;
using Villsource.FSH.Modules.People.Contracts.Constants;
using Villsource.FSH.Modules.People.Contracts.v1.CostAllocations;
using Villsource.FSH.Modules.People.Data;
using Villsource.FSH.Modules.People.Features.v1.CostAllocations.Mappers;
using Villsource.FSH.Modules.People.Services;

namespace Villsource.FSH.Modules.People.Features.v1.CostAllocations.Commands;

public sealed class ScheduleWorkerCostAllocationCommandHandler(
    PeopleDbContext dbContext,
    IWorkRelationshipAggregateLoader aggregateLoader,
    IOrganizationReferenceValidator orgValidator,
    IWorkforceTransactionRecorder transactionRecorder)
    : IRequestHandler<ScheduleWorkerCostAllocationCommand, string>
{
    public async ValueTask<string> Handle(ScheduleWorkerCostAllocationCommand request, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(request);

        var wr = await aggregateLoader
            .RequireByRefIdAsync(request.WorkRelationshipRefId, WorkRelationshipLoadInclude.CostAllocations, cancellationToken)
            .ConfigureAwait(false);

        var seen = new HashSet<string>(StringComparer.Ordinal);
        foreach (var line in request.Lines)
        {
            var trimmedRef = line.CostCenterRefId.Trim();
            if (!seen.Add(trimmedRef))
            {
                throw new InvalidOperationException($"Duplicate Cost Center '{trimmedRef}' in cost allocation schedule.");
            }
        }

        var resolvedLines = new List<(string CostCenterRefId, string CostCenterCode, decimal Percentage)>(request.Lines.Count);
        foreach (var line in request.Lines)
        {
            var cc = await orgValidator
                .RequireActiveCostCenterInLegalEntityAsync(line.CostCenterRefId, wr.LegalEntityRefId, cancellationToken)
                .ConfigureAwait(false);

            resolvedLines.Add((cc.RefId, cc.Code, line.Percentage));
        }

        var prevSchedule = wr.GetCostAllocationAsOf(request.EffectiveFromUtc);
        var beforeSnapshot = prevSchedule?.ToSnapshot();

        var created = wr.ScheduleCostAllocation(
            personRefId: wr.Person!.ReferenceId,
            effectiveFromUtc: request.EffectiveFromUtc,
            effectiveToUtc: request.EffectiveToUtc,
            lines: resolvedLines,
            reason: request.Reason);

        var tx = transactionRecorder.CreateEntry(
            personId: wr.PersonId,
            personRefId: wr.Person.ReferenceId,
            actionType: WorkforceActionType.CostAllocationChanged,
            summary: $"Scheduled Cost Center split ({string.Join(", ", created.Lines.Select(l => $"{l.CostCenterCode}:{l.Percentage:0.##}%"))})",
            effectiveDateUtc: created.EffectiveFrom,
            workRelationshipId: wr.Id,
            workRelationshipRefId: wr.ReferenceId,
            legalEntityRefId: wr.LegalEntityRefId,
            reasonCode: request.Reason,
            sourceChannel: request.SourceChannel,
            sourceDocumentRef: request.SourceDocumentRef,
            approvedByUserId: request.ApprovedByUserId,
            beforeSnapshot: beforeSnapshot,
            afterSnapshot: created.ToSnapshot());

        created.AttachTransaction(tx.Id);

        await dbContext.SaveChangesAsync(cancellationToken).ConfigureAwait(false);
        return created.ReferenceId;
    }
}

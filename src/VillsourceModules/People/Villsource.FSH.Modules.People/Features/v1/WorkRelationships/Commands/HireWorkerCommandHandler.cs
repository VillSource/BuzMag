using FSH.Framework.Core.Exceptions;
using Mediator;
using Microsoft.EntityFrameworkCore;
using Villsource.FSH.Exceptions;
using Villsource.FSH.Modules.People.Contracts.Constants;
using Villsource.FSH.Modules.People.Contracts.v1.WorkRelationships;
using Villsource.FSH.Modules.People.Data;
using Villsource.FSH.Modules.People.Domain.WorkRelationships;
using Villsource.FSH.Modules.People.Features.v1.WorkRelationships.Mappers;
using Villsource.FSH.Modules.People.Jobs;
using Villsource.FSH.Modules.People.Services;

namespace Villsource.FSH.Modules.People.Features.v1.WorkRelationships.Commands;

public sealed class HireWorkerCommandHandler(
    PeopleDbContext dbContext,
    IOrganizationReferenceValidator orgValidator,
    IWorkforceTransactionRecorder transactionRecorder,
    IPeopleEffectiveStateSyncJob syncJob)
    : IRequestHandler<HireWorkerCommand, string>
{
    public async ValueTask<string> Handle(HireWorkerCommand request, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(request);

        var person = await dbContext.Persons
            .FirstOrDefaultAsync(p => p.ReferenceId == request.PersonRefId.Trim(), cancellationToken)
            .ConfigureAwait(false)
            ?? throw new NotFoundException($"Person '{request.PersonRefId}' was not found.");

        if (!person.IsActive)
        {
            throw new InvalidOperationException($"Cannot hire inactive person '{person.ReferenceId}'.");
        }

        var legalEntity = await orgValidator
            .RequireLegalEntityAsync(request.LegalEntityRefId, cancellationToken)
            .ConfigureAwait(false);

        var normCode = WorkRelationshipRules.NormalizeAndValidateWorkerCode(request.WorkerCode);
        var codeExists = await dbContext.WorkRelationships
            .AnyAsync(w => w.LegalEntityRefId == legalEntity.RefId && w.WorkerCode == normCode, cancellationToken)
            .ConfigureAwait(false);

        if (codeExists)
        {
            throw new ConflictException($"Worker code '{normCode}' already exists in legal entity '{legalEntity.Code}'.");
        }

        var activeSameEntity = await dbContext.WorkRelationships
            .AnyAsync(w => w.PersonId == person.Id && w.LegalEntityRefId == legalEntity.RefId && w.IsActive, cancellationToken)
            .ConfigureAwait(false);

        if (activeSameEntity)
        {
            throw new ConflictException(
                $"Person '{person.ReferenceId}' already has an active work relationship in legal entity '{legalEntity.Code}'.");
        }

        var wr = WorkRelationship.Hire(
            personId: person.Id,
            personRefId: person.ReferenceId,
            legalEntityRefId: legalEntity.RefId,
            workerCode: normCode,
            workerType: request.WorkerType,
            engagementCategory: request.EngagementCategory,
            hireDateUtc: request.HireDateUtc,
            hasProbation: request.HasProbation,
            probationEndDateUtc: request.ProbationEndDateUtc,
            expectedEndDateUtc: request.ExpectedEndDateUtc,
            noticePeriodDays: request.NoticePeriodDays,
            agencyVendorRefId: request.AgencyVendorRefId,
            isPrimaryRelationship: request.IsPrimaryRelationship,
            reason: request.Reason);

        if (request.InitialPrimaryPosition is not null)
        {
            await InitialPositionSeedingHelper
                .AssignInitialPrimaryPositionAsync(
                    wr,
                    person.ReferenceId,
                    legalEntity,
                    request.InitialPrimaryPosition,
                    request.Reason ?? "Initial hire seat",
                    orgValidator,
                    cancellationToken)
                .ConfigureAwait(false);
        }

        if (request.InitialCostAllocations is { Count: > 0 })
        {
            var seen = new HashSet<string>(StringComparer.Ordinal);
            foreach (var line in request.InitialCostAllocations)
            {
                var trimmedRef = line.CostCenterRefId.Trim();
                if (!seen.Add(trimmedRef))
                {
                    throw new InvalidOperationException($"Duplicate Cost Center '{trimmedRef}' in initial cost allocation schedule.");
                }
            }

            var resolvedLines = new List<(string CostCenterRefId, string CostCenterCode, decimal Percentage)>(request.InitialCostAllocations.Count);
            foreach (var line in request.InitialCostAllocations)
            {
                var cc = await orgValidator
                    .RequireActiveCostCenterInLegalEntityAsync(line.CostCenterRefId, legalEntity.RefId, cancellationToken)
                    .ConfigureAwait(false);
                resolvedLines.Add((cc.RefId, cc.Code, line.Percentage));
            }

            wr.ScheduleCostAllocation(
                personRefId: person.ReferenceId,
                effectiveFromUtc: wr.HireDate,
                effectiveToUtc: wr.ExpectedEndDate,
                lines: resolvedLines,
                reason: request.Reason ?? "Initial hire cost allocation");
        }

        var tx = transactionRecorder.CreateEntry(
            personId: person.Id,
            personRefId: person.ReferenceId,
            actionType: WorkforceActionType.Hire,
            summary: $"Hired as '{wr.WorkerType}' ({wr.WorkerCode}) in legal entity '{legalEntity.Code}'",
            effectiveDateUtc: wr.HireDate,
            workRelationshipId: wr.Id,
            workRelationshipRefId: wr.ReferenceId,
            legalEntityRefId: wr.LegalEntityRefId,
            reasonCode: request.Reason,
            sourceChannel: request.SourceChannel,
            sourceDocumentRef: request.SourceDocumentRef,
            approvedByUserId: request.ApprovedByUserId,
            afterSnapshot: wr.ToSnapshot());

        foreach (var period in wr.Periods)
        {
            period.AttachTransaction(tx.Id);
        }

        foreach (var seat in wr.PositionAssignments)
        {
            seat.AttachTransaction(tx.Id);
        }

        foreach (var sched in wr.CostAllocationSchedules)
        {
            sched.AttachTransaction(tx.Id);
        }

        await dbContext.WorkRelationships.AddAsync(wr, cancellationToken).ConfigureAwait(false);
        await dbContext.SaveChangesAsync(cancellationToken).ConfigureAwait(false);

        syncJob.TryScheduleAt(wr.HireDate);
        return wr.ReferenceId;
    }
}

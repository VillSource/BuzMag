using FSH.Framework.Core.Exceptions;
using Mediator;
using Microsoft.EntityFrameworkCore;
using Villsource.FSH.Exceptions;
using Villsource.FSH.Modules.People.Contracts.Constants;
using Villsource.FSH.Modules.People.Contracts.v1.WorkRelationships;
using Villsource.FSH.Modules.People.Data;
using Villsource.FSH.Modules.People.Domain.WorkRelationships;
using Villsource.FSH.Modules.People.Jobs;
using Villsource.FSH.Modules.People.Services;

namespace Villsource.FSH.Modules.People.Features.v1.WorkRelationships;

internal static class WorkRelationshipSnapshotHelper
{
    public static object ToSnapshot(WorkRelationship wr) => new
    {
        wr.ReferenceId,
        wr.LegalEntityRefId,
        wr.WorkerCode,
        wr.WorkerType,
        wr.EngagementCategory,
        wr.AgencyVendorRefId,
        wr.CurrentStatus,
        wr.OriginalHireDate,
        wr.HireDate,
        wr.ProbationEndDate,
        wr.ExpectedEndDate,
        wr.TerminationDate,
        wr.TerminationCategory,
        wr.IsPrimaryRelationship,
        wr.IsActive
    };
}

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

        // Prevent concurrent active relationship for the same Person in the exact same LegalEntity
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
            var pos = await orgValidator
                .RequireActivePositionInLegalEntityAsync(request.InitialPrimaryPosition.PositionRefId, legalEntity.RefId, cancellationToken)
                .ConfigureAwait(false);

            await orgValidator
                .ValidateOptionalTaxBranchInLegalEntityAsync(legalEntity, request.InitialPrimaryPosition.WorkLocationTaxBranchRefId)
                .ConfigureAwait(false);

            wr.AssignPosition(
                personRefId: person.ReferenceId,
                orgUnitRefId: pos.OrgUnitRefId!,
                positionRefId: pos.RefId,
                positionCode: pos.Code,
                positionTitle: pos.InternationalTitle,
                assignmentType: PositionAssignmentType.Primary.Key,
                isPrimary: true,
                effectiveFromUtc: wr.HireDate,
                effectiveToUtc: wr.ExpectedEndDate,
                ftePercentage: request.InitialPrimaryPosition.FtePercentage,
                defaultCostCenterRefId: pos.CostCenter?.RefId,
                workLocationTaxBranchRefId: request.InitialPrimaryPosition.WorkLocationTaxBranchRefId ?? pos.WorkLocationTaxBranchRefId,
                reason: request.InitialPrimaryPosition.Reason ?? request.Reason ?? "Initial hire seat");
        }

        if (request.InitialCostAllocations is { Count: > 0 })
        {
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
            afterSnapshot: WorkRelationshipSnapshotHelper.ToSnapshot(wr));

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

public sealed class RehireWorkerCommandHandler(
    PeopleDbContext dbContext,
    IOrganizationReferenceValidator orgValidator,
    IWorkforceTransactionRecorder transactionRecorder,
    IPeopleEffectiveStateSyncJob syncJob)
    : IRequestHandler<RehireWorkerCommand, string>
{
    public async ValueTask<string> Handle(RehireWorkerCommand request, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(request);

        var wr = await LoadWorkRelationshipAggregateAsync(dbContext, request.WorkRelationshipRefId, cancellationToken)
            .ConfigureAwait(false);

        var before = WorkRelationshipSnapshotHelper.ToSnapshot(wr);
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

            var pos = await orgValidator
                .RequireActivePositionInLegalEntityAsync(request.InitialPrimaryPosition.PositionRefId, legalEntity.RefId, cancellationToken)
                .ConfigureAwait(false);

            await orgValidator
                .ValidateOptionalTaxBranchInLegalEntityAsync(legalEntity, request.InitialPrimaryPosition.WorkLocationTaxBranchRefId)
                .ConfigureAwait(false);

            wr.AssignPosition(
                personRefId: wr.Person.ReferenceId,
                orgUnitRefId: pos.OrgUnitRefId!,
                positionRefId: pos.RefId,
                positionCode: pos.Code,
                positionTitle: pos.InternationalTitle,
                assignmentType: PositionAssignmentType.Primary.Key,
                isPrimary: true,
                effectiveFromUtc: wr.HireDate,
                effectiveToUtc: wr.ExpectedEndDate,
                ftePercentage: request.InitialPrimaryPosition.FtePercentage,
                defaultCostCenterRefId: pos.CostCenter?.RefId,
                workLocationTaxBranchRefId: request.InitialPrimaryPosition.WorkLocationTaxBranchRefId ?? pos.WorkLocationTaxBranchRefId,
                reason: request.InitialPrimaryPosition.Reason ?? request.Reason ?? "Rehire seat");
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
            afterSnapshot: WorkRelationshipSnapshotHelper.ToSnapshot(wr));

        slice.AttachTransaction(tx.Id);

        await dbContext.SaveChangesAsync(cancellationToken).ConfigureAwait(false);
        syncJob.TryScheduleAt(slice.EffectiveFrom);
        return wr.ReferenceId;
    }

    internal static async Task<WorkRelationship> LoadWorkRelationshipAggregateAsync(
        PeopleDbContext dbContext,
        string workRelationshipRefId,
        CancellationToken cancellationToken)
    {
        var wr = await dbContext.WorkRelationships
            .Include(w => w.Person)
            .Include(w => w.Periods)
            .Include(w => w.PositionAssignments)
            .Include(w => w.CostAllocationSchedules)
                .ThenInclude(s => s.Lines)
            .FirstOrDefaultAsync(w => w.ReferenceId == workRelationshipRefId.Trim(), cancellationToken)
            .ConfigureAwait(false)
            ?? throw new NotFoundException($"Work relationship '{workRelationshipRefId}' was not found.");

        if (wr.Person is null)
        {
            throw new NotFoundException($"Person for work relationship '{workRelationshipRefId}' was not found.");
        }

        return wr;
    }
}

public sealed class ConfirmProbationCommandHandler(
    PeopleDbContext dbContext,
    IWorkforceTransactionRecorder transactionRecorder,
    IPeopleEffectiveStateSyncJob syncJob)
    : IRequestHandler<ConfirmProbationCommand, string>
{
    public async ValueTask<string> Handle(ConfirmProbationCommand request, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(request);
        var wr = await RehireWorkerCommandHandler.LoadWorkRelationshipAggregateAsync(dbContext, request.WorkRelationshipRefId, cancellationToken).ConfigureAwait(false);

        var before = WorkRelationshipSnapshotHelper.ToSnapshot(wr);
        var slice = wr.ConfirmProbation(wr.Person!.ReferenceId, request.EffectiveDateUtc, request.Reason);

        var tx = transactionRecorder.CreateEntry(
            personId: wr.PersonId,
            personRefId: wr.Person.ReferenceId,
            actionType: WorkforceActionType.ProbationConfirmed,
            summary: $"Confirmed probation for worker '{wr.WorkerCode}'",
            effectiveDateUtc: slice.EffectiveFrom,
            workRelationshipId: wr.Id,
            workRelationshipRefId: wr.ReferenceId,
            legalEntityRefId: wr.LegalEntityRefId,
            reasonCode: request.Reason,
            sourceChannel: request.SourceChannel,
            sourceDocumentRef: request.SourceDocumentRef,
            approvedByUserId: request.ApprovedByUserId,
            beforeSnapshot: before,
            afterSnapshot: WorkRelationshipSnapshotHelper.ToSnapshot(wr));

        slice.AttachTransaction(tx.Id);

        await dbContext.SaveChangesAsync(cancellationToken).ConfigureAwait(false);
        syncJob.TryScheduleAt(slice.EffectiveFrom);
        return wr.ReferenceId;
    }
}

public sealed class ExtendProbationCommandHandler(
    PeopleDbContext dbContext,
    IWorkforceTransactionRecorder transactionRecorder)
    : IRequestHandler<ExtendProbationCommand, string>
{
    public async ValueTask<string> Handle(ExtendProbationCommand request, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(request);
        var wr = await RehireWorkerCommandHandler.LoadWorkRelationshipAggregateAsync(dbContext, request.WorkRelationshipRefId, cancellationToken).ConfigureAwait(false);

        var before = WorkRelationshipSnapshotHelper.ToSnapshot(wr);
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
            afterSnapshot: WorkRelationshipSnapshotHelper.ToSnapshot(wr));

        await dbContext.SaveChangesAsync(cancellationToken).ConfigureAwait(false);
        return wr.ReferenceId;
    }
}

public sealed class UpdateWorkRelationshipTermsCommandHandler(
    PeopleDbContext dbContext,
    IWorkforceTransactionRecorder transactionRecorder,
    IPeopleEffectiveStateSyncJob syncJob)
    : IRequestHandler<UpdateWorkRelationshipTermsCommand, string>
{
    public async ValueTask<string> Handle(UpdateWorkRelationshipTermsCommand request, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(request);
        var wr = await RehireWorkerCommandHandler.LoadWorkRelationshipAggregateAsync(dbContext, request.WorkRelationshipRefId, cancellationToken).ConfigureAwait(false);

        var before = WorkRelationshipSnapshotHelper.ToSnapshot(wr);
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
                afterSnapshot: WorkRelationshipSnapshotHelper.ToSnapshot(wr));

            await dbContext.SaveChangesAsync(cancellationToken).ConfigureAwait(false);
            syncJob.TryScheduleAt(request.EffectiveDateUtc);
        }

        return wr.ReferenceId;
    }
}

public sealed class StartLeaveOfAbsenceCommandHandler(
    PeopleDbContext dbContext,
    IWorkforceTransactionRecorder transactionRecorder,
    IPeopleEffectiveStateSyncJob syncJob)
    : IRequestHandler<StartLeaveOfAbsenceCommand, string>
{
    public async ValueTask<string> Handle(StartLeaveOfAbsenceCommand request, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(request);
        var wr = await RehireWorkerCommandHandler.LoadWorkRelationshipAggregateAsync(dbContext, request.WorkRelationshipRefId, cancellationToken).ConfigureAwait(false);

        var before = WorkRelationshipSnapshotHelper.ToSnapshot(wr);
        var slice = wr.StartLeaveOfAbsence(wr.Person!.ReferenceId, request.EffectiveDateUtc, request.Reason);

        var tx = transactionRecorder.CreateEntry(
            personId: wr.PersonId,
            personRefId: wr.Person.ReferenceId,
            actionType: WorkforceActionType.LeaveStarted,
            summary: $"Started Leave of Absence for worker '{wr.WorkerCode}'",
            effectiveDateUtc: slice.EffectiveFrom,
            workRelationshipId: wr.Id,
            workRelationshipRefId: wr.ReferenceId,
            legalEntityRefId: wr.LegalEntityRefId,
            reasonCode: request.Reason,
            sourceChannel: request.SourceChannel,
            sourceDocumentRef: request.SourceDocumentRef,
            approvedByUserId: request.ApprovedByUserId,
            beforeSnapshot: before,
            afterSnapshot: WorkRelationshipSnapshotHelper.ToSnapshot(wr));

        slice.AttachTransaction(tx.Id);
        await dbContext.SaveChangesAsync(cancellationToken).ConfigureAwait(false);
        syncJob.TryScheduleAt(slice.EffectiveFrom);
        return wr.ReferenceId;
    }
}

public sealed class ReturnFromLeaveCommandHandler(
    PeopleDbContext dbContext,
    IWorkforceTransactionRecorder transactionRecorder,
    IPeopleEffectiveStateSyncJob syncJob)
    : IRequestHandler<ReturnFromLeaveCommand, string>
{
    public async ValueTask<string> Handle(ReturnFromLeaveCommand request, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(request);
        var wr = await RehireWorkerCommandHandler.LoadWorkRelationshipAggregateAsync(dbContext, request.WorkRelationshipRefId, cancellationToken).ConfigureAwait(false);

        var before = WorkRelationshipSnapshotHelper.ToSnapshot(wr);
        var slice = wr.ReturnFromLeave(wr.Person!.ReferenceId, request.EffectiveDateUtc, request.Reason);

        var tx = transactionRecorder.CreateEntry(
            personId: wr.PersonId,
            personRefId: wr.Person.ReferenceId,
            actionType: WorkforceActionType.LeaveReturned,
            summary: $"Returned from Leave of Absence for worker '{wr.WorkerCode}'",
            effectiveDateUtc: slice.EffectiveFrom,
            workRelationshipId: wr.Id,
            workRelationshipRefId: wr.ReferenceId,
            legalEntityRefId: wr.LegalEntityRefId,
            reasonCode: request.Reason,
            sourceChannel: request.SourceChannel,
            sourceDocumentRef: request.SourceDocumentRef,
            approvedByUserId: request.ApprovedByUserId,
            beforeSnapshot: before,
            afterSnapshot: WorkRelationshipSnapshotHelper.ToSnapshot(wr));

        slice.AttachTransaction(tx.Id);
        await dbContext.SaveChangesAsync(cancellationToken).ConfigureAwait(false);
        syncJob.TryScheduleAt(slice.EffectiveFrom);
        return wr.ReferenceId;
    }
}

public sealed class SuspendWorkerCommandHandler(
    PeopleDbContext dbContext,
    IWorkforceTransactionRecorder transactionRecorder,
    IPeopleEffectiveStateSyncJob syncJob)
    : IRequestHandler<SuspendWorkerCommand, string>
{
    public async ValueTask<string> Handle(SuspendWorkerCommand request, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(request);
        var wr = await RehireWorkerCommandHandler.LoadWorkRelationshipAggregateAsync(dbContext, request.WorkRelationshipRefId, cancellationToken).ConfigureAwait(false);

        var before = WorkRelationshipSnapshotHelper.ToSnapshot(wr);
        var slice = wr.Suspend(wr.Person!.ReferenceId, request.EffectiveDateUtc, request.Reason);

        var tx = transactionRecorder.CreateEntry(
            personId: wr.PersonId,
            personRefId: wr.Person.ReferenceId,
            actionType: WorkforceActionType.Suspended,
            summary: $"Suspended worker '{wr.WorkerCode}'",
            effectiveDateUtc: slice.EffectiveFrom,
            workRelationshipId: wr.Id,
            workRelationshipRefId: wr.ReferenceId,
            legalEntityRefId: wr.LegalEntityRefId,
            reasonCode: request.Reason,
            sourceChannel: request.SourceChannel,
            sourceDocumentRef: request.SourceDocumentRef,
            approvedByUserId: request.ApprovedByUserId,
            beforeSnapshot: before,
            afterSnapshot: WorkRelationshipSnapshotHelper.ToSnapshot(wr));

        slice.AttachTransaction(tx.Id);
        await dbContext.SaveChangesAsync(cancellationToken).ConfigureAwait(false);
        syncJob.TryScheduleAt(slice.EffectiveFrom);
        return wr.ReferenceId;
    }
}

public sealed class ReinstateWorkerCommandHandler(
    PeopleDbContext dbContext,
    IWorkforceTransactionRecorder transactionRecorder,
    IPeopleEffectiveStateSyncJob syncJob)
    : IRequestHandler<ReinstateWorkerCommand, string>
{
    public async ValueTask<string> Handle(ReinstateWorkerCommand request, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(request);
        var wr = await RehireWorkerCommandHandler.LoadWorkRelationshipAggregateAsync(dbContext, request.WorkRelationshipRefId, cancellationToken).ConfigureAwait(false);

        var before = WorkRelationshipSnapshotHelper.ToSnapshot(wr);
        var slice = wr.Reinstate(wr.Person!.ReferenceId, request.EffectiveDateUtc, request.Reason);

        var tx = transactionRecorder.CreateEntry(
            personId: wr.PersonId,
            personRefId: wr.Person.ReferenceId,
            actionType: WorkforceActionType.Reinstated,
            summary: $"Reinstated worker '{wr.WorkerCode}'",
            effectiveDateUtc: slice.EffectiveFrom,
            workRelationshipId: wr.Id,
            workRelationshipRefId: wr.ReferenceId,
            legalEntityRefId: wr.LegalEntityRefId,
            reasonCode: request.Reason,
            sourceChannel: request.SourceChannel,
            sourceDocumentRef: request.SourceDocumentRef,
            approvedByUserId: request.ApprovedByUserId,
            beforeSnapshot: before,
            afterSnapshot: WorkRelationshipSnapshotHelper.ToSnapshot(wr));

        slice.AttachTransaction(tx.Id);
        await dbContext.SaveChangesAsync(cancellationToken).ConfigureAwait(false);
        syncJob.TryScheduleAt(slice.EffectiveFrom);
        return wr.ReferenceId;
    }
}

public sealed class TerminateWorkerCommandHandler(
    PeopleDbContext dbContext,
    IWorkforceTransactionRecorder transactionRecorder,
    IPeopleEffectiveStateSyncJob syncJob)
    : IRequestHandler<TerminateWorkerCommand, string>
{
    public async ValueTask<string> Handle(TerminateWorkerCommand request, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(request);
        var wr = await RehireWorkerCommandHandler.LoadWorkRelationshipAggregateAsync(dbContext, request.WorkRelationshipRefId, cancellationToken).ConfigureAwait(false);

        var before = WorkRelationshipSnapshotHelper.ToSnapshot(wr);
        var slice = wr.Terminate(
            personRefId: wr.Person!.ReferenceId,
            userId: wr.Person.UserId,
            terminationDateUtc: request.TerminationDateUtc,
            terminationCategory: request.TerminationCategory,
            reason: request.Reason,
            isEligibleForRehire: request.IsEligibleForRehire);

        var tx = transactionRecorder.CreateEntry(
            personId: wr.PersonId,
            personRefId: wr.Person.ReferenceId,
            actionType: WorkforceActionType.Terminated,
            summary: $"Terminated worker '{wr.WorkerCode}' ({wr.TerminationCategory})",
            effectiveDateUtc: slice.EffectiveFrom,
            workRelationshipId: wr.Id,
            workRelationshipRefId: wr.ReferenceId,
            legalEntityRefId: wr.LegalEntityRefId,
            reasonCode: request.TerminationCategory,
            notes: request.Reason,
            sourceChannel: request.SourceChannel,
            sourceDocumentRef: request.SourceDocumentRef,
            approvedByUserId: request.ApprovedByUserId,
            beforeSnapshot: before,
            afterSnapshot: WorkRelationshipSnapshotHelper.ToSnapshot(wr));

        slice.AttachTransaction(tx.Id);
        await dbContext.SaveChangesAsync(cancellationToken).ConfigureAwait(false);
        syncJob.TryScheduleAt(slice.EffectiveFrom);
        return wr.ReferenceId;
    }
}

public sealed class CancelPreHireCommandHandler(
    PeopleDbContext dbContext,
    IWorkforceTransactionRecorder transactionRecorder)
    : IRequestHandler<CancelPreHireCommand, string>
{
    public async ValueTask<string> Handle(CancelPreHireCommand request, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(request);
        var wr = await RehireWorkerCommandHandler.LoadWorkRelationshipAggregateAsync(dbContext, request.WorkRelationshipRefId, cancellationToken).ConfigureAwait(false);

        var before = WorkRelationshipSnapshotHelper.ToSnapshot(wr);
        wr.CancelPreHire(wr.Person!.ReferenceId, request.Reason);

        // Mark scheduled HIRE transactions for this relationship as Cancelled
        var scheduledKey = TransactionLifecycleState.Scheduled.Key;
        var scheduledTxs = await dbContext.WorkforceTransactions
            .Where(t => t.WorkRelationshipId == wr.Id && t.LifecycleState == scheduledKey)
            .ToListAsync(cancellationToken)
            .ConfigureAwait(false);

        foreach (var stx in scheduledTxs)
        {
            stx.MarkCancelled();
        }

        transactionRecorder.CreateEntry(
            personId: wr.PersonId,
            personRefId: wr.Person.ReferenceId,
            actionType: WorkforceActionType.PreHireCancelled,
            summary: $"Cancelled pre-hire for worker '{wr.WorkerCode}'",
            effectiveDateUtc: DateTimeOffset.UtcNow,
            workRelationshipId: wr.Id,
            workRelationshipRefId: wr.ReferenceId,
            legalEntityRefId: wr.LegalEntityRefId,
            reasonCode: request.Reason,
            sourceChannel: request.SourceChannel,
            sourceDocumentRef: request.SourceDocumentRef,
            beforeSnapshot: before,
            afterSnapshot: WorkRelationshipSnapshotHelper.ToSnapshot(wr));

        await dbContext.SaveChangesAsync(cancellationToken).ConfigureAwait(false);
        return wr.ReferenceId;
    }
}

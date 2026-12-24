using Villsource.FSH.Modules.People.Contracts.Constants;
using Villsource.FSH.Modules.People.Domain.PositionAssignments;

namespace Villsource.FSH.Modules.People.Domain.WorkRelationships;

public sealed partial class WorkRelationship
{
    public PositionAssignment AssignPosition(
        string personRefId,
        string orgUnitRefId,
        string positionRefId,
        string positionCode,
        string positionTitle,
        string assignmentType,
        bool isPrimary,
        DateTimeOffset effectiveFromUtc,
        DateTimeOffset? effectiveToUtc = null,
        decimal ftePercentage = 100m,
        string? defaultCostCenterRefId = null,
        string? workLocationTaxBranchRefId = null,
        string? reason = null)
    {
        EnsureNotDeleted();
        EnsureNotTerminatedOrCancelled();

        var resolvedType = PositionAssignmentType.FromKey(assignmentType);
        if (resolvedType == PositionAssignmentType.Primary)
        {
            isPrimary = true;
        }

        var (utcFrom, utcTo) = PositionAssignmentRules.NormalizeAndValidateWindow(effectiveFromUtc, effectiveToUtc);

        if (utcFrom < HireDate)
        {
            throw new InvalidOperationException("Position assignment EffectiveFrom cannot be earlier than the work relationship HireDate.");
        }

        if (isPrimary)
        {
            var overlappingPrimary = _positionAssignments.FirstOrDefault(a =>
                a.IsPrimary && a.OverlapsWith(utcFrom, utcTo));

            if (overlappingPrimary is not null)
            {
                throw new InvalidOperationException(
                    $"Worker already has a primary position assignment ('{overlappingPrimary.PositionCode}') overlapping [{utcFrom:O}, {utcTo?.ToString("O") ?? "open"}). Use TransferPrimaryPosition to hand off primary seats.");
            }
        }

        if (_positionAssignments.Any(a =>
                a.PositionRefId == positionRefId.Trim() &&
                a.AssignmentType == resolvedType.Key &&
                a.OverlapsWith(utcFrom, utcTo)))
        {
            throw new InvalidOperationException(
                $"An overlapping '{resolvedType.Key}' assignment for position '{positionCode}' already exists on this work relationship.");
        }

        if (resolvedType.ConsumesHeadcountByDefault)
        {
            var concurrentFte = _positionAssignments
                .Where(a => a.ConsumesHeadcount && a.IsEffectiveAt(utcFrom))
                .Sum(a => a.FtePercentage);

            if (concurrentFte + ftePercentage > PositionAssignmentRules.MaxCombinedWorkerFte)
            {
                throw new InvalidOperationException(
                    $"Combined FTE across concurrent positions would exceed {PositionAssignmentRules.MaxCombinedWorkerFte}% (resulting FTE: {concurrentFte + ftePercentage:F2}%).");
            }
        }

        var assignment = PositionAssignment.Create(
            workRelationshipId: Id,
            workRelationshipRefId: ReferenceId,
            personId: PersonId,
            personRefId: personRefId,
            legalEntityRefId: LegalEntityRefId,
            orgUnitRefId: orgUnitRefId,
            positionRefId: positionRefId,
            positionCode: positionCode,
            positionTitle: positionTitle,
            assignmentType: resolvedType.Key,
            isPrimary: isPrimary,
            effectiveFrom: utcFrom,
            effectiveTo: utcTo,
            ftePercentage: ftePercentage,
            defaultCostCenterRefId: defaultCostCenterRefId,
            workLocationTaxBranchRefId: workLocationTaxBranchRefId,
            reason: reason);

        _positionAssignments.Add(assignment);
        return assignment;
    }

    public (PositionAssignment? ClosedPreviousPrimary, PositionAssignment NewPrimary) TransferPrimaryPosition(
        string personRefId,
        string newOrgUnitRefId,
        string newPositionRefId,
        string newPositionCode,
        string newPositionTitle,
        DateTimeOffset effectiveDateUtc,
        decimal ftePercentage = 100m,
        string? newDefaultCostCenterRefId = null,
        string? workLocationTaxBranchRefId = null,
        string? reason = null)
    {
        EnsureNotDeleted();
        EnsureNotTerminatedOrCancelled();
        ArgumentException.ThrowIfNullOrWhiteSpace(newPositionRefId);
        var utcEffective = effectiveDateUtc.ToUniversalTime();
        if (utcEffective < HireDate)
        {
            throw new InvalidOperationException("Transfer effective date cannot be earlier than HireDate.");
        }

        var futurePrimary = _positionAssignments.FirstOrDefault(a =>
            !a.IsDeleted &&
            a.IsPrimary &&
            (!a.EffectiveTo.HasValue || a.EffectiveTo.Value > a.EffectiveFrom) &&
            a.EffectiveFrom >= utcEffective);

        if (futurePrimary is not null)
        {
            throw new InvalidOperationException(
                $"A primary position assignment ('{futurePrimary.PositionCode}') is already scheduled on or after '{utcEffective:O}'. Cancel or adjust it first.");
        }

        var currentPrimary = _positionAssignments
            .Where(a => a.IsPrimary && a.IsEffectiveAt(utcEffective))
            .OrderByDescending(a => a.EffectiveFrom)
            .FirstOrDefault();

        if (currentPrimary is not null &&
            string.Equals(currentPrimary.PositionRefId, newPositionRefId.Trim(), StringComparison.Ordinal))
        {
            throw new InvalidOperationException($"Worker is already assigned to primary position '{newPositionCode}' at '{utcEffective:O}'.");
        }

        currentPrimary?.End(utcEffective, ReferenceId, personRefId, reason ?? "Primary position transferred");

        var created = AssignPosition(
            personRefId: personRefId,
            orgUnitRefId: newOrgUnitRefId,
            positionRefId: newPositionRefId,
            positionCode: newPositionCode,
            positionTitle: newPositionTitle,
            assignmentType: PositionAssignmentType.Primary.Key,
            isPrimary: true,
            effectiveFromUtc: utcEffective,
            effectiveToUtc: TerminationDate,
            ftePercentage: ftePercentage,
            defaultCostCenterRefId: newDefaultCostCenterRefId,
            workLocationTaxBranchRefId: workLocationTaxBranchRefId,
            reason: reason);

        return (currentPrimary, created);
    }

    public PositionAssignment? GetPrimaryPositionAsOf(DateTimeOffset asOfUtc) =>
        _positionAssignments
            .Where(a => a.IsPrimary && a.IsEffectiveAt(asOfUtc))
            .OrderByDescending(a => a.EffectiveFrom)
            .FirstOrDefault();
}

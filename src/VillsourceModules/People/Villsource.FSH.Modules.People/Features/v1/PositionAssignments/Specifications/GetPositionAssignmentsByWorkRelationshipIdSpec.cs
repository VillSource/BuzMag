using FSH.Framework.Persistence;
using Villsource.FSH.Modules.People.Contracts.v1.PositionAssignments;
using Villsource.FSH.Modules.People.Domain.PositionAssignments;

namespace Villsource.FSH.Modules.People.Features.v1.PositionAssignments.Specifications;

internal sealed class GetPositionAssignmentsByWorkRelationshipIdSpec : Specification<PositionAssignment, PositionAssignmentDto>
{
    public GetPositionAssignmentsByWorkRelationshipIdSpec(
        Guid workRelationshipId,
        string workRelationshipRefId,
        string personRefId,
        bool activeOnlyAtAsOf,
        DateTimeOffset evaluatedUtc)
    {
        Where(a => a.WorkRelationshipId == workRelationshipId);

        if (activeOnlyAtAsOf)
        {
            Where(a =>
                (!a.EffectiveTo.HasValue || a.EffectiveTo.Value > a.EffectiveFrom) &&
                a.EffectiveFrom <= evaluatedUtc &&
                (!a.EffectiveTo.HasValue || a.EffectiveTo.Value > evaluatedUtc));
        }

        OrderByDescending(a => a.IsPrimary);
        ThenByDescending(a => a.EffectiveFrom);

        Select(a => new PositionAssignmentDto(
            a.ReferenceId,
            workRelationshipRefId,
            personRefId,
            a.LegalEntityRefId,
            a.OrgUnitRefId,
            a.PositionRefId,
            a.PositionCode,
            a.PositionTitle,
            a.DefaultCostCenterRefId,
            a.WorkLocationTaxBranchRefId,
            a.AssignmentType,
            a.IsPrimary,
            a.ConsumesHeadcount,
            a.FtePercentage,
            a.EffectiveFrom,
            a.EffectiveTo,
            (!a.EffectiveTo.HasValue || a.EffectiveTo.Value > a.EffectiveFrom) &&
                a.EffectiveFrom <= evaluatedUtc &&
                (!a.EffectiveTo.HasValue || a.EffectiveTo.Value > evaluatedUtc),
            a.Reason,
            a.SourceTransactionId));
    }
}

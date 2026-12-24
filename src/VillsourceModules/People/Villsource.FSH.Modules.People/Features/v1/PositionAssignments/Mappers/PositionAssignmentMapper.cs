using Riok.Mapperly.Abstractions;
using Villsource.FSH.Modules.People.Contracts.v1.PositionAssignments;
using Villsource.FSH.Modules.People.Domain.PositionAssignments;

namespace Villsource.FSH.Modules.People.Features.v1.PositionAssignments.Mappers;

internal sealed record PositionAssignmentSnapshot(
    string ReferenceId,
    string PositionRefId,
    string PositionCode,
    string PositionTitle,
    string OrgUnitRefId,
    string AssignmentType,
    bool IsPrimary,
    bool ConsumesHeadcount,
    decimal FtePercentage,
    string? WorkLocationTaxBranchRefId,
    DateTimeOffset EffectiveFrom,
    DateTimeOffset? EffectiveTo);

[Mapper(RequiredMappingStrategy = RequiredMappingStrategy.Target)]
internal static partial class PositionAssignmentMapper
{
    internal static partial PositionAssignmentSnapshot ToSnapshot(this PositionAssignment assignment);

    [MapValue(nameof(PositionAssignmentDto.WorkRelationshipRefId), "")]
    [MapValue(nameof(PositionAssignmentDto.PersonRefId), "")]
    [MapValue(nameof(PositionAssignmentDto.IsEffectiveAtEvaluatedTime), false)]
    private static partial PositionAssignmentDto ToBaseDto(this PositionAssignment assignment);

    internal static PositionAssignmentDto ToDto(
        this PositionAssignment assignment,
        string workRelationshipRefId,
        string personRefId,
        DateTimeOffset evaluatedUtc) =>
        assignment.ToBaseDto() with
        {
            WorkRelationshipRefId = workRelationshipRefId,
            PersonRefId = personRefId,
            IsEffectiveAtEvaluatedTime = assignment.IsEffectiveAt(evaluatedUtc)
        };
}

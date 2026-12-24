using System.Diagnostics.CodeAnalysis;
using Riok.Mapperly.Abstractions;
using Villsource.FSH.Modules.People.Contracts.Services.Dtos;
using Villsource.FSH.Modules.People.Contracts.v1.CostAllocations;
using Villsource.FSH.Modules.People.Domain.CostAllocations;

namespace Villsource.FSH.Modules.People.Features.v1.CostAllocations.Mappers;

internal sealed record CostAllocationLineSnapshot(string CostCenterCode, decimal Percentage);

internal sealed record CostAllocationScheduleSnapshot(
    string ReferenceId,
    DateTimeOffset EffectiveFrom,
    DateTimeOffset? EffectiveTo,
    IReadOnlyList<CostAllocationLineSnapshot> Lines);

[Mapper(RequiredMappingStrategy = RequiredMappingStrategy.Target)]
internal static partial class CostAllocationMapper
{
    internal static partial CostAllocationLineDto ToLineDto(this CostAllocationLine line);

    internal static partial EffectiveCostAllocationLineDto ToEffectiveLineDto(this CostAllocationLine line);

    internal static partial CostAllocationLineSnapshot ToLineSnapshot(this CostAllocationLine line);

    [MapPropertyFromSource(nameof(CostAllocationScheduleSnapshot.Lines), Use = nameof(MapLineSnapshots))]
    internal static partial CostAllocationScheduleSnapshot ToSnapshot(this CostAllocationSchedule schedule);

    [MapValue(nameof(CostAllocationScheduleDto.WorkRelationshipRefId), "")]
    [MapValue(nameof(CostAllocationScheduleDto.PersonRefId), "")]
    [MapValue(nameof(CostAllocationScheduleDto.IsEffectiveAtEvaluatedTime), false)]
    [MapPropertyFromSource(nameof(CostAllocationScheduleDto.Lines), Use = nameof(MapLines))]
    private static partial CostAllocationScheduleDto ToBaseDto(this CostAllocationSchedule schedule);

    internal static CostAllocationScheduleDto ToDto(
        this CostAllocationSchedule schedule,
        string workRelationshipRefId,
        string personRefId,
        DateTimeOffset evaluatedUtc) =>
        schedule.ToBaseDto() with
        {
            WorkRelationshipRefId = workRelationshipRefId,
            PersonRefId = personRefId,
            IsEffectiveAtEvaluatedTime = schedule.IsEffectiveAt(evaluatedUtc)
        };

    [SuppressMessage("Performance", "CA1859:Use concrete types when possible for improved performance")]
    private static IReadOnlyList<CostAllocationLineDto> MapLines(CostAllocationSchedule schedule) =>
        schedule.Lines
            .Where(l => !l.IsDeleted)
            .OrderByDescending(l => l.Percentage)
            .Select(ToLineDto)
            .ToList();

    [SuppressMessage("Performance", "CA1859:Use concrete types when possible for improved performance")]
    private static IReadOnlyList<CostAllocationLineSnapshot> MapLineSnapshots(CostAllocationSchedule schedule) =>
        schedule.Lines
            .Where(l => !l.IsDeleted)
            .Select(ToLineSnapshot)
            .ToList();
}

using Riok.Mapperly.Abstractions;
using Villsource.BuzMag.Organization.Contracts.Services.Dtos;
using Villsource.BuzMag.People.Contracts.Services.Dtos;

namespace Villsource.BuzMag.Workflows.Features.v1.NotifyForAction;

[Mapper(RequiredMappingStrategy = RequiredMappingStrategy.Target)]
internal static partial class NotifyTargetMapper
{
    [MapProperty([nameof(PersonDirectoryDto.PrimarySeat), nameof(WorkerSeatSummaryDto.PositionRefId)], nameof(NotifyTargetDto.PositionRefId))]
    [MapProperty([nameof(PersonDirectoryDto.PrimarySeat), nameof(WorkerSeatSummaryDto.PositionCode)], nameof(NotifyTargetDto.PositionCode))]
    [MapProperty([nameof(PersonDirectoryDto.PrimarySeat), nameof(WorkerSeatSummaryDto.PositionTitle)], nameof(NotifyTargetDto.PositionTitle))]
    [MapProperty([nameof(PersonDirectoryDto.PrimarySeat), nameof(WorkerSeatSummaryDto.OrgUnitRefId)], nameof(NotifyTargetDto.OrgUnitRefId))]
    internal static partial NotifyTargetDto ToNotifyTarget(
        this PersonDirectoryDto person,
        string? resolutionSource,
        int? stepOrder = null);

    internal static NotifyTargetDto ToNotifyTarget(
        this WorkerDirectoryDto worker,
        ChainOfCommandPositionDto position,
        string? orgUnitRefId,
        string? resolutionSource,
        int? stepOrder = null)
        => worker.ToNotifyTarget(
            position.RefId,
            position.Code,
            position.Title,
            orgUnitRefId ?? position.OrgUnitRefId,
            resolutionSource,
            stepOrder);

    private static partial NotifyTargetDto ToNotifyTarget(
        this WorkerDirectoryDto worker,
        string? positionRefId,
        string? positionCode,
        string? positionTitle,
        string? orgUnitRefId,
        string? resolutionSource,
        int? stepOrder = null);
}

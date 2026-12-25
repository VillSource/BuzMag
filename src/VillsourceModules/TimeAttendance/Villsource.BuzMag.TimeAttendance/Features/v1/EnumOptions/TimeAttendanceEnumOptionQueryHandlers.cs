using Mediator;
using Villsource.BuzMag.TimeAttendance.Contracts.Constants;
using Villsource.BuzMag.TimeAttendance.Contracts.v1.EnumOptions;
using Villsource.ObjectValue;

namespace Villsource.BuzMag.TimeAttendance.Features.v1.EnumOptions;

internal static class TimeAttendanceEnumHelper
{
    internal static IReadOnlyList<UnifiedOptionItemDto> FilterByKeyword(
        IEnumerable<UnifiedOptionItemDto> items,
        string? keyword)
    {
        if (string.IsNullOrWhiteSpace(keyword)) return items.ToList();
        string norm = keyword.Trim();
        return items.Where(i =>
                i.Value.Contains(norm, StringComparison.OrdinalIgnoreCase) ||
                i.Label.Contains(norm, StringComparison.OrdinalIgnoreCase) ||
                (i.Description?.Contains(norm, StringComparison.OrdinalIgnoreCase) == true))
            .ToList();
    }
}

public sealed class GetScheduleModeEnumOptionsQueryHandler
    : IRequestHandler<GetScheduleModeEnumOptionsQuery, IReadOnlyList<UnifiedOptionItemDto>>
{
    public ValueTask<IReadOnlyList<UnifiedOptionItemDto>> Handle(
        GetScheduleModeEnumOptionsQuery request,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(request);
        var items = ScheduleMode.Items.OrderBy(i => i.SortOrder).Select(i => new UnifiedOptionItemDto(
            i.Key, i.DisplayName, i.Description, false,
            new Dictionary<string, object> { ["key"] = i.Key, ["sortOrder"] = i.SortOrder }));
        return ValueTask.FromResult(TimeAttendanceEnumHelper.FilterByKeyword(items, request.Keyword));
    }
}

public sealed class GetHolidayBehaviorEnumOptionsQueryHandler
    : IRequestHandler<GetHolidayBehaviorEnumOptionsQuery, IReadOnlyList<UnifiedOptionItemDto>>
{
    public ValueTask<IReadOnlyList<UnifiedOptionItemDto>> Handle(
        GetHolidayBehaviorEnumOptionsQuery request,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(request);
        var items = HolidayBehavior.Items.OrderBy(i => i.SortOrder).Select(i => new UnifiedOptionItemDto(
            i.Key, i.DisplayName, i.Description, false,
            new Dictionary<string, object> { ["key"] = i.Key, ["sortOrder"] = i.SortOrder }));
        return ValueTask.FromResult(TimeAttendanceEnumHelper.FilterByKeyword(items, request.Keyword));
    }
}

public sealed class GetRosterEntryTypeEnumOptionsQueryHandler
    : IRequestHandler<GetRosterEntryTypeEnumOptionsQuery, IReadOnlyList<UnifiedOptionItemDto>>
{
    public ValueTask<IReadOnlyList<UnifiedOptionItemDto>> Handle(
        GetRosterEntryTypeEnumOptionsQuery request,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(request);
        var items = RosterEntryType.Items.OrderBy(i => i.SortOrder).Select(i => new UnifiedOptionItemDto(
            i.Key, i.DisplayName, i.Description, false,
            new Dictionary<string, object> { ["key"] = i.Key, ["sortOrder"] = i.SortOrder }));
        return ValueTask.FromResult(TimeAttendanceEnumHelper.FilterByKeyword(items, request.Keyword));
    }
}

public sealed class GetRosterStatusEnumOptionsQueryHandler
    : IRequestHandler<GetRosterStatusEnumOptionsQuery, IReadOnlyList<UnifiedOptionItemDto>>
{
    public ValueTask<IReadOnlyList<UnifiedOptionItemDto>> Handle(
        GetRosterStatusEnumOptionsQuery request,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(request);
        var items = RosterStatus.Items.OrderBy(i => i.SortOrder).Select(i => new UnifiedOptionItemDto(
            i.Key, i.DisplayName, i.Description, false,
            new Dictionary<string, object> { ["key"] = i.Key, ["sortOrder"] = i.SortOrder }));
        return ValueTask.FromResult(TimeAttendanceEnumHelper.FilterByKeyword(items, request.Keyword));
    }
}

public sealed class GetEffectiveDayTypeEnumOptionsQueryHandler
    : IRequestHandler<GetEffectiveDayTypeEnumOptionsQuery, IReadOnlyList<UnifiedOptionItemDto>>
{
    public ValueTask<IReadOnlyList<UnifiedOptionItemDto>> Handle(
        GetEffectiveDayTypeEnumOptionsQuery request,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(request);
        var items = EffectiveDayType.Items.OrderBy(i => i.SortOrder).Select(i => new UnifiedOptionItemDto(
            i.Key, i.DisplayName, i.Description, false,
            new Dictionary<string, object> { ["key"] = i.Key, ["sortOrder"] = i.SortOrder }));
        return ValueTask.FromResult(TimeAttendanceEnumHelper.FilterByKeyword(items, request.Keyword));
    }
}

public sealed class GetScheduleResolutionSourceEnumOptionsQueryHandler
    : IRequestHandler<GetScheduleResolutionSourceEnumOptionsQuery, IReadOnlyList<UnifiedOptionItemDto>>
{
    public ValueTask<IReadOnlyList<UnifiedOptionItemDto>> Handle(
        GetScheduleResolutionSourceEnumOptionsQuery request,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(request);
        var items = ScheduleResolutionSource.Items.OrderBy(i => i.SortOrder).Select(i => new UnifiedOptionItemDto(
            i.Key, i.DisplayName, i.Description, false,
            new Dictionary<string, object> { ["key"] = i.Key, ["sortOrder"] = i.SortOrder }));
        return ValueTask.FromResult(TimeAttendanceEnumHelper.FilterByKeyword(items, request.Keyword));
    }
}

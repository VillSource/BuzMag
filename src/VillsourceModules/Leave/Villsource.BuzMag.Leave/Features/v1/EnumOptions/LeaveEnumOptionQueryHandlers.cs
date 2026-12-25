using Mediator;
using Villsource.BuzMag.Leave.Contracts.Constants;
using Villsource.BuzMag.Leave.Contracts.v1.EnumOptions;
using Villsource.ObjectValue;

namespace Villsource.BuzMag.Leave.Features.v1.EnumOptions;

internal static class LeaveEnumHelper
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

public sealed class GetLeaveUnitTypeEnumOptionsQueryHandler
    : IRequestHandler<GetLeaveUnitTypeEnumOptionsQuery, IReadOnlyList<UnifiedOptionItemDto>>
{
    public ValueTask<IReadOnlyList<UnifiedOptionItemDto>> Handle(
        GetLeaveUnitTypeEnumOptionsQuery request,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(request);
        var items = LeaveUnitType.Items.OrderBy(i => i.SortOrder).Select(i => new UnifiedOptionItemDto(
            i.Key, i.DisplayName, i.Description, false,
            new Dictionary<string, object> { ["key"] = i.Key, ["sortOrder"] = i.SortOrder }));
        return ValueTask.FromResult(LeaveEnumHelper.FilterByKeyword(items, request.Keyword));
    }
}

public sealed class GetLeaveDayPortionEnumOptionsQueryHandler
    : IRequestHandler<GetLeaveDayPortionEnumOptionsQuery, IReadOnlyList<UnifiedOptionItemDto>>
{
    public ValueTask<IReadOnlyList<UnifiedOptionItemDto>> Handle(
        GetLeaveDayPortionEnumOptionsQuery request,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(request);
        var items = LeaveDayPortion.Items.OrderBy(i => i.SortOrder).Select(i => new UnifiedOptionItemDto(
            i.Key, i.DisplayName, i.Description, false,
            new Dictionary<string, object> { ["key"] = i.Key, ["sortOrder"] = i.SortOrder }));
        return ValueTask.FromResult(LeaveEnumHelper.FilterByKeyword(items, request.Keyword));
    }
}

public sealed class GetAccrualTypeEnumOptionsQueryHandler
    : IRequestHandler<GetAccrualTypeEnumOptionsQuery, IReadOnlyList<UnifiedOptionItemDto>>
{
    public ValueTask<IReadOnlyList<UnifiedOptionItemDto>> Handle(
        GetAccrualTypeEnumOptionsQuery request,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(request);
        var items = AccrualType.Items.OrderBy(i => i.SortOrder).Select(i => new UnifiedOptionItemDto(
            i.Key, i.DisplayName, i.Description, false,
            new Dictionary<string, object> { ["key"] = i.Key, ["sortOrder"] = i.SortOrder }));
        return ValueTask.FromResult(LeaveEnumHelper.FilterByKeyword(items, request.Keyword));
    }
}

public sealed class GetLeaveLedgerTransactionTypeEnumOptionsQueryHandler
    : IRequestHandler<GetLeaveLedgerTransactionTypeEnumOptionsQuery, IReadOnlyList<UnifiedOptionItemDto>>
{
    public ValueTask<IReadOnlyList<UnifiedOptionItemDto>> Handle(
        GetLeaveLedgerTransactionTypeEnumOptionsQuery request,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(request);
        var items = LeaveLedgerTransactionType.Items.OrderBy(i => i.SortOrder).Select(i => new UnifiedOptionItemDto(
            i.Key, i.DisplayName, i.Description, false,
            new Dictionary<string, object> { ["key"] = i.Key, ["sortOrder"] = i.SortOrder }));
        return ValueTask.FromResult(LeaveEnumHelper.FilterByKeyword(items, request.Keyword));
    }
}

public sealed class GetLeaveRequestStatusEnumOptionsQueryHandler
    : IRequestHandler<GetLeaveRequestStatusEnumOptionsQuery, IReadOnlyList<UnifiedOptionItemDto>>
{
    public ValueTask<IReadOnlyList<UnifiedOptionItemDto>> Handle(
        GetLeaveRequestStatusEnumOptionsQuery request,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(request);
        var items = LeaveRequestStatus.Items.OrderBy(i => i.SortOrder).Select(i => new UnifiedOptionItemDto(
            i.Key, i.DisplayName, i.Description, false,
            new Dictionary<string, object> { ["key"] = i.Key, ["sortOrder"] = i.SortOrder }));
        return ValueTask.FromResult(LeaveEnumHelper.FilterByKeyword(items, request.Keyword));
    }
}

public sealed class GetWorkflowDispatchStatusEnumOptionsQueryHandler
    : IRequestHandler<GetWorkflowDispatchStatusEnumOptionsQuery, IReadOnlyList<UnifiedOptionItemDto>>
{
    public ValueTask<IReadOnlyList<UnifiedOptionItemDto>> Handle(
        GetWorkflowDispatchStatusEnumOptionsQuery request,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(request);
        var items = WorkflowDispatchStatus.Items.OrderBy(i => i.SortOrder).Select(i => new UnifiedOptionItemDto(
            i.Key, i.DisplayName, i.Description, false,
            new Dictionary<string, object> { ["key"] = i.Key, ["sortOrder"] = i.SortOrder }));
        return ValueTask.FromResult(LeaveEnumHelper.FilterByKeyword(items, request.Keyword));
    }
}

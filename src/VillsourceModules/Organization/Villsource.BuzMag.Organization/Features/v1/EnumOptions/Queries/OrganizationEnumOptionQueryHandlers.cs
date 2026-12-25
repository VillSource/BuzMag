using Mediator;
using Villsource.BuzMag.Organization.Contracts.Constants;
using Villsource.BuzMag.Organization.Contracts.v1.EnumOptions.Queries;
using Villsource.ObjectValue;

namespace Villsource.BuzMag.Organization.Features.v1.EnumOptions.Queries;

internal static class EnumOptionQueryHelper
{
    internal static IReadOnlyList<UnifiedOptionItemDto> FilterByKeyword(
        IEnumerable<UnifiedOptionItemDto> items,
        string? keyword)
    {
        if (string.IsNullOrWhiteSpace(keyword))
        {
            return items.ToList();
        }

        string normalized = keyword.Trim();
        return items.Where(item =>
                item.Label.Contains(normalized, StringComparison.OrdinalIgnoreCase) ||
                item.Value.Contains(normalized, StringComparison.OrdinalIgnoreCase))
            .ToList();
    }
}

public sealed class GetJobLevelCategoryEnumOptionsQueryHandler
    : IRequestHandler<GetJobLevelCategoryEnumOptionsQuery, IReadOnlyList<UnifiedOptionItemDto>>
{
    public ValueTask<IReadOnlyList<UnifiedOptionItemDto>> Handle(
        GetJobLevelCategoryEnumOptionsQuery request,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(request);

        var items = JobLevelCategory.Items
            .OrderBy(item => item.SortOrder)
            .Select(item => new UnifiedOptionItemDto(
                Value: item.Key,
                Label: item.DisplayName,
                Description: null,
                Disable: false,
                Metadata: new Dictionary<string, object>
                {
                    ["key"] = item.Key,
                    ["sortOrder"] = item.SortOrder
                }));

        return ValueTask.FromResult(EnumOptionQueryHelper.FilterByKeyword(items, request.Keyword));
    }
}

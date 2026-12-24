using Villsource.ObjectValue;

namespace Villsource.FSH.Modules.People.Features.v1.Options.Queries;

internal static class EnumOptionsProjection
{
    public static IReadOnlyList<UnifiedOptionItemDto> FilterAndMap<TEnum>(
        IEnumerable<TEnum> items,
        Func<TEnum, string> getKey,
        Func<TEnum, string> getLabel,
        Func<TEnum, int> getOrder,
        string? keyword)
    {
        return items
            .Where(i =>
                string.IsNullOrWhiteSpace(keyword) ||
                getKey(i).Contains(keyword.Trim(), StringComparison.OrdinalIgnoreCase) ||
                getLabel(i).Contains(keyword.Trim(), StringComparison.OrdinalIgnoreCase))
            .OrderBy(getOrder)
            .Select(i => new UnifiedOptionItemDto(
                Value: getKey(i),
                Label: getLabel(i),
                Description: null,
                Disable: false,
                Metadata: new Dictionary<string, object>(StringComparer.Ordinal)
                {
                    ["sortOrder"] = getOrder(i)
                }))
            .ToList();
    }
}

using System.Collections.Concurrent;
using Villsource.ObjectValue;

namespace Villsource.FSH.Modules.People.Features.v1.Options.Queries;

internal static class EnumOptionsProjection
{
    private static readonly ConcurrentDictionary<Type, object> UnfilteredCache = new();

    public static IReadOnlyList<UnifiedOptionItemDto> FilterAndMap<TEnum>(
        IEnumerable<TEnum> items,
        Func<TEnum, string> getKey,
        Func<TEnum, string> getLabel,
        Func<TEnum, int> getOrder,
        string? keyword)
    {
        if (string.IsNullOrWhiteSpace(keyword))
        {
            return (IReadOnlyList<UnifiedOptionItemDto>)UnfilteredCache.GetOrAdd(
                typeof(TEnum),
                _ => items
                    .OrderBy(getOrder)
                    .Select(i => ToOptionItem(getKey(i), getLabel(i), getOrder(i)))
                    .ToArray());
        }

        string trimmed = keyword.Trim();
        return items
            .Where(i =>
                getKey(i).Contains(trimmed, StringComparison.OrdinalIgnoreCase) ||
                getLabel(i).Contains(trimmed, StringComparison.OrdinalIgnoreCase))
            .OrderBy(getOrder)
            .Select(i => ToOptionItem(getKey(i), getLabel(i), getOrder(i)))
            .ToList();
    }

    private static UnifiedOptionItemDto ToOptionItem(string key, string label, int sortOrder) =>
        new(
            Value: key,
            Label: label,
            Description: null,
            Disable: false,
            Metadata: new Dictionary<string, object>(StringComparer.Ordinal)
            {
                ["sortOrder"] = sortOrder
            });
}

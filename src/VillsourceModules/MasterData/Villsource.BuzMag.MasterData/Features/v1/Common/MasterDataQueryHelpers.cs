using System.Linq.Expressions;
using FSH.Framework.Core.Context;
using FSH.Framework.Shared.Persistence;
using Villsource.BuzMag.MasterData.Data;

namespace Villsource.BuzMag.MasterData.Features.v1.Common;

internal static class MasterDataQueryHelpers
{
    internal static bool UseILike(MasterDataDbContext dbContext) =>
        dbContext.Database.ProviderName?.Contains("InMemory", StringComparison.OrdinalIgnoreCase) != true;

    internal static (int Page, int Size) NormalizePage(int pageNumber, int pageSize) =>
        (pageNumber < 1 ? 1 : pageNumber, pageSize is < 1 or > 200 ? 20 : pageSize);

    internal static PagedResponse<T> BuildPagedResponse<T>(
        IReadOnlyList<T> items,
        int page,
        int size,
        long total) => new()
    {
        Items = items,
        PageNumber = page,
        PageSize = size,
        TotalCount = total,
        TotalPages = (int)Math.Ceiling(total / (double)size)
    };

    internal static string? ResolveActor(ICurrentUser? currentUser)
    {
        if (currentUser is null || !currentUser.IsAuthenticated())
        {
            return null;
        }

        Guid userId = currentUser.GetUserId();
        return userId != Guid.Empty ? userId.ToString() : currentUser.Name;
    }
}

internal sealed class SortColumnMap<T>
{
    private readonly Dictionary<string, Func<IQueryable<T>, bool, bool, IOrderedQueryable<T>>> _columns = new(StringComparer.OrdinalIgnoreCase);

    public SortColumnMap<T> Add<TKey>(string name, Expression<Func<T, TKey>> selector)
    {
        _columns[name] = (q, isFirst, desc) =>
        {
            if (isFirst)
            {
                return desc ? q.OrderByDescending(selector) : q.OrderBy(selector);
            }

            var ordered = (IOrderedQueryable<T>)q;
            return desc ? ordered.ThenByDescending(selector) : ordered.ThenBy(selector);
        };
        return this;
    }

    public IOrderedQueryable<T> Apply(
        IQueryable<T> source,
        string? sort,
        Func<IQueryable<T>, IOrderedQueryable<T>> defaultOrder)
    {
        if (string.IsNullOrWhiteSpace(sort))
        {
            return defaultOrder(source);
        }

        IOrderedQueryable<T>? ordered = null;
        foreach (string rawToken in sort.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries))
        {
            bool descending = false;
            string field = rawToken;
            if (field.StartsWith('-'))
            {
                descending = true;
                field = field[1..].Trim();
            }
            else if (field.StartsWith('+'))
            {
                field = field[1..].Trim();
            }
            else if (field.EndsWith(" desc", StringComparison.OrdinalIgnoreCase))
            {
                descending = true;
                field = field[..^5].Trim();
            }
            else if (field.EndsWith(" asc", StringComparison.OrdinalIgnoreCase))
            {
                field = field[..^4].Trim();
            }

            if (_columns.TryGetValue(field, out var applier))
            {
                ordered = applier(ordered ?? source, ordered is null, descending);
            }
        }

        return ordered ?? defaultOrder(source);
    }
}

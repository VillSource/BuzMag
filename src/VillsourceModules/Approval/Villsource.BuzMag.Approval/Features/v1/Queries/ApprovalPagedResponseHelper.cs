using FSH.Framework.Shared.Persistence;
using Microsoft.EntityFrameworkCore;

namespace Villsource.BuzMag.Approval.Features.v1.Queries;

internal static class ApprovalPagedResponseHelper
{
    public const int DefaultPageNumber = 1;
    public const int DefaultPageSize = 20;
    public const int MaxPageSize = 100;
    public const int MaxKeywordLength = 200;

    public static async Task<PagedResponse<T>> CreateAsync<T>(
        IQueryable<T> query,
        int? pageNumber,
        int? pageSize,
        CancellationToken cancellationToken)
    {
        int normalizedPage = pageNumber.HasValue && pageNumber.Value >= 1
            ? pageNumber.Value
            : DefaultPageNumber;

        int normalizedSize = pageSize.HasValue && pageSize.Value >= 1
            ? Math.Min(pageSize.Value, MaxPageSize)
            : DefaultPageSize;

        long totalCount = await query.LongCountAsync(cancellationToken).ConfigureAwait(false);
        List<T> items = totalCount == 0
            ? []
            : await query
                .Skip((normalizedPage - 1) * normalizedSize)
                .Take(normalizedSize)
                .ToListAsync(cancellationToken)
                .ConfigureAwait(false);

        int totalPages = totalCount == 0 ? 0 : (int)Math.Ceiling(totalCount / (double)normalizedSize);

        return new PagedResponse<T>
        {
            Items = items,
            PageNumber = normalizedPage,
            PageSize = normalizedSize,
            TotalCount = totalCount,
            TotalPages = totalPages,
        };
    }

    public static string BuildILikePattern(string keyword)
    {
        string escaped = keyword
            .Trim()
            .Replace("\\", "\\\\", StringComparison.Ordinal)
            .Replace("%", "\\%", StringComparison.Ordinal)
            .Replace("_", "\\_", StringComparison.Ordinal);

        return $"%{escaped}%";
    }
}

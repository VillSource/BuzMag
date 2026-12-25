using FSH.Framework.Shared.Persistence;
using Microsoft.EntityFrameworkCore;

namespace Villsource.BuzMag.Leave.Features.v1;

internal static class PagedResponseHelper
{
    public static async Task<PagedResponse<T>> CreateAsync<T>(
        IQueryable<T> query,
        int pageNumber,
        int pageSize,
        CancellationToken cancellationToken)
    {
        int normalizedPage = pageNumber < 1 ? 1 : pageNumber;
        int normalizedSize = pageSize < 1 ? 20 : pageSize;

        long totalCount = await query.LongCountAsync(cancellationToken).ConfigureAwait(false);
        var items = await query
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
            TotalPages = totalPages
        };
    }
}

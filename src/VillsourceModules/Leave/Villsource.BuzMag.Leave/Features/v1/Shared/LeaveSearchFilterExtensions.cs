using FSH.Framework.Shared.Persistence;
using Microsoft.EntityFrameworkCore;
using Villsource.BuzMag.Leave.Data;
using Villsource.BuzMag.Leave.Domain.LeavePolicies;
using Villsource.BuzMag.Leave.Domain.LeaveTypes;

namespace Villsource.BuzMag.Leave.Features.v1.Shared;

internal static class LeaveSearchFilterExtensions
{
    public static (int PageNumber, int PageSize) NormalizePaging(int pageNumber, int pageSize) =>
        (pageNumber < 1 ? 1 : pageNumber, pageSize is < 1 or > 200 ? 20 : pageSize);

    public static PagedResponse<T> EmptyPage<T>(int pageNumber, int pageSize) => new()
    {
        Items = [],
        PageNumber = pageNumber,
        PageSize = pageSize,
        TotalCount = 0,
        TotalPages = 0
    };

    public static IQueryable<LeaveType> ApplyKeywordFilter(
        this IQueryable<LeaveType> query,
        LeaveDbContext dbContext,
        string? keyword)
    {
        if (string.IsNullOrWhiteSpace(keyword))
        {
            return query;
        }

        string trimmed = keyword.Trim();
        if (dbContext.Database.IsNpgsql())
        {
            string pattern = $"%{trimmed}%";
            return query.Where(x =>
                EF.Functions.ILike((string)(object)x.Code, pattern)
                || EF.Functions.ILike(x.Name, pattern));
        }

        return query.Where(x =>
            x.Code.Value.Contains(trimmed, StringComparison.OrdinalIgnoreCase)
            || x.Name.Contains(trimmed, StringComparison.OrdinalIgnoreCase));
    }

    public static IQueryable<LeavePolicy> ApplyKeywordFilter(
        this IQueryable<LeavePolicy> query,
        LeaveDbContext dbContext,
        string? keyword)
    {
        if (string.IsNullOrWhiteSpace(keyword))
        {
            return query;
        }

        string trimmed = keyword.Trim();
        if (dbContext.Database.IsNpgsql())
        {
            string pattern = $"%{trimmed}%";
            return query.Where(x =>
                EF.Functions.ILike((string)(object)x.Code, pattern)
                || EF.Functions.ILike(x.Name, pattern));
        }

        return query.Where(x =>
            x.Code.Value.Contains(trimmed, StringComparison.OrdinalIgnoreCase)
            || x.Name.Contains(trimmed, StringComparison.OrdinalIgnoreCase));
    }
}

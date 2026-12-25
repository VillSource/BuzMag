using System.Net;
using Finbuckle.MultiTenant.Abstractions;
using FluentValidation;
using FSH.Framework.Core.Exceptions;
using FSH.Framework.Shared.Multitenancy;
using FSH.Framework.Shared.Persistence;
using Mediator;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Caching.Hybrid;
using Villsource.BuzMag.MasterData.Contracts.Dtos.Holidays;
using Villsource.BuzMag.MasterData.Contracts.v1.Holidays;
using Villsource.BuzMag.MasterData.Data;
using Villsource.BuzMag.MasterData.Domain.Holidays;
using Villsource.BuzMag.MasterData.Features.v1.Common;

namespace Villsource.BuzMag.MasterData.Features.v1.Holidays.Queries;

internal static class HolidayMappings
{
    internal static readonly SortColumnMap<HolidayCalendar> SortMap = new SortColumnMap<HolidayCalendar>()
        .Add("code", c => c.Code)
        .Add("name", c => c.Name)
        .Add("internationalName", c => c.InternationalName)
        .Add("countryCode", c => c.CountryCode)
        .Add("isSystemTemplate", c => c.IsSystemTemplate)
        .Add("isActive", c => c.IsActive);

    internal static HolidayEntryDto ToEntryDto(HolidayEntry e, string holidayCalendarRefId) => new(
        e.ReferenceId,
        holidayCalendarRefId,
        e.HolidayDate,
        e.Year,
        e.Name,
        e.InternationalName,
        e.HolidayType.Key,
        e.SubstituteForDate,
        e.IsPaidByDefault);

    internal static HolidayCalendarSummaryDto ToSummaryDto(HolidayCalendar c) => new(
        c.ReferenceId,
        c.Code,
        c.Name,
        c.InternationalName,
        c.CountryCode,
        c.Description,
        c.IsSystemTemplate,
        c.IsActive);

    internal static HolidayCalendarDto ToDto(HolidayCalendar c, IReadOnlyList<HolidayEntry> entries) => new(
        c.ReferenceId,
        c.Code,
        c.Name,
        c.InternationalName,
        c.CountryCode,
        c.Description,
        c.IsSystemTemplate,
        c.IsActive,
        entries.Select(e => ToEntryDto(e, c.ReferenceId)).ToList());
}

public sealed class GetHolidayCalendarByRefIdQueryHandler(
    MasterDataDbContext dbContext) : IQueryHandler<GetHolidayCalendarByRefIdQuery, HolidayCalendarDto>
{
    public async ValueTask<HolidayCalendarDto> Handle(GetHolidayCalendarByRefIdQuery query, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(query);

        string refId = query.RefId.Trim();
        var calendar = await dbContext.HolidayCalendars
            .AsNoTracking()
            .FirstOrDefaultAsync(c => c.ReferenceId == refId, cancellationToken)
            .ConfigureAwait(false)
            ?? throw new NotFoundException($"Holiday calendar '{refId}' was not found.");

        var entries = await dbContext.HolidayEntries
            .AsNoTracking()
            .Where(e => e.HolidayCalendarId == calendar.Id)
            .OrderBy(e => e.HolidayDate)
            .ToListAsync(cancellationToken)
            .ConfigureAwait(false);

        return HolidayMappings.ToDto(calendar, entries);
    }
}

public sealed class GetHolidayCalendarByCodeQueryHandler(
    MasterDataDbContext dbContext) : IQueryHandler<GetHolidayCalendarByCodeQuery, HolidayCalendarDto>
{
    public async ValueTask<HolidayCalendarDto> Handle(GetHolidayCalendarByCodeQuery query, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(query);

        string code = query.Code.Trim().ToUpperInvariant();
        var calendar = await dbContext.HolidayCalendars
            .AsNoTracking()
            .FirstOrDefaultAsync(c => c.Code == code, cancellationToken)
            .ConfigureAwait(false)
            ?? throw new NotFoundException($"Holiday calendar '{code}' was not found.");

        var entries = await dbContext.HolidayEntries
            .AsNoTracking()
            .Where(e => e.HolidayCalendarId == calendar.Id)
            .OrderBy(e => e.HolidayDate)
            .ToListAsync(cancellationToken)
            .ConfigureAwait(false);

        return HolidayMappings.ToDto(calendar, entries);
    }
}

public sealed class SearchHolidayCalendarsQueryHandler(
    MasterDataDbContext dbContext) : IQueryHandler<SearchHolidayCalendarsQuery, PagedResponse<HolidayCalendarSummaryDto>>
{
    public async ValueTask<PagedResponse<HolidayCalendarSummaryDto>> Handle(
        SearchHolidayCalendarsQuery query,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(query);

        var (page, size) = MasterDataQueryHelpers.NormalizePage(query.PageNumber, query.PageSize);
        var src = dbContext.HolidayCalendars.AsNoTracking().AsQueryable();

        if (!string.IsNullOrWhiteSpace(query.CountryCode))
        {
            string countryCode = query.CountryCode.Trim().ToUpperInvariant();
            src = src.Where(c => c.CountryCode == countryCode);
        }

        if (query.IsActive.HasValue)
        {
            src = src.Where(c => c.IsActive == query.IsActive.Value);
        }

        if (query.IsSystemTemplate.HasValue)
        {
            src = src.Where(c => c.IsSystemTemplate == query.IsSystemTemplate.Value);
        }

        if (!string.IsNullOrWhiteSpace(query.Keyword))
        {
            string kw = query.Keyword.Trim();
            src = MasterDataQueryHelpers.UseILike(dbContext)
                ? src.Where(c =>
                    EF.Functions.ILike(c.Code, $"%{kw}%") ||
                    EF.Functions.ILike(c.Name, $"%{kw}%") ||
                    EF.Functions.ILike(c.InternationalName, $"%{kw}%"))
                : src.Where(c =>
                    c.Code.Contains(kw, StringComparison.OrdinalIgnoreCase) ||
                    c.Name.Contains(kw, StringComparison.OrdinalIgnoreCase) ||
                    c.InternationalName.Contains(kw, StringComparison.OrdinalIgnoreCase));
        }

        long total = await src.LongCountAsync(cancellationToken).ConfigureAwait(false);
        var ordered = HolidayMappings.SortMap.Apply(src, query.Sort, s => s.OrderBy(c => c.Code));
        var items = await ordered.Skip((page - 1) * size).Take(size).ToListAsync(cancellationToken).ConfigureAwait(false);

        return MasterDataQueryHelpers.BuildPagedResponse(
            items.Select(HolidayMappings.ToSummaryDto).ToList(),
            page,
            size,
            total);
    }
}

public sealed class SearchHolidayCalendarsQueryValidator : AbstractValidator<SearchHolidayCalendarsQuery>
{
    public SearchHolidayCalendarsQueryValidator()
    {
        RuleFor(x => x.PageNumber).GreaterThanOrEqualTo(1);
        RuleFor(x => x.PageSize).InclusiveBetween(1, 200);
        RuleFor(x => x.CountryCode).Length(2).Matches("^[A-Za-z]{2}$")
            .When(x => !string.IsNullOrWhiteSpace(x.CountryCode));
    }
}

public sealed class GetHolidayEntriesByYearQueryHandler(
    MasterDataDbContext dbContext) : IQueryHandler<GetHolidayEntriesByYearQuery, IReadOnlyList<HolidayEntryDto>>
{
    public async ValueTask<IReadOnlyList<HolidayEntryDto>> Handle(
        GetHolidayEntriesByYearQuery query,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(query);

        string calendarRefId = query.HolidayCalendarRefId.Trim();
        var calendar = await dbContext.HolidayCalendars
            .AsNoTracking()
            .Where(c => c.ReferenceId == calendarRefId)
            .Select(c => new { c.Id, c.ReferenceId })
            .FirstOrDefaultAsync(cancellationToken)
            .ConfigureAwait(false)
            ?? throw new NotFoundException($"Holiday calendar '{calendarRefId}' was not found.");

        var entries = await dbContext.HolidayEntries
            .AsNoTracking()
            .Where(e => e.HolidayCalendarId == calendar.Id && e.Year == query.Year)
            .OrderBy(e => e.HolidayDate)
            .ToListAsync(cancellationToken)
            .ConfigureAwait(false);

        return entries.Select(e => HolidayMappings.ToEntryDto(e, calendar.ReferenceId)).ToList();
    }
}

public sealed class GetHolidayEntriesByYearQueryValidator : AbstractValidator<GetHolidayEntriesByYearQuery>
{
    public GetHolidayEntriesByYearQueryValidator()
    {
        RuleFor(x => x.HolidayCalendarRefId).NotEmpty();
        RuleFor(x => x.Year).InclusiveBetween(1900, 9999);
    }
}

public sealed class GetHolidaysInRangeQueryHandler(
    MasterDataDbContext dbContext,
    HybridCache? cache = null,
    IMultiTenantContextAccessor<AppTenantInfo>? tenantAccessor = null)
    : IQueryHandler<GetHolidaysInRangeQuery, IReadOnlyList<HolidayEntryDto>>
{
    public async ValueTask<IReadOnlyList<HolidayEntryDto>> Handle(
        GetHolidaysInRangeQuery query,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(query);

        if (query.FromDate > query.ToDate)
        {
            throw new CustomException("FromDate must be less than or equal to ToDate.", [], HttpStatusCode.BadRequest);
        }

        string calendarRefId = query.HolidayCalendarRefId.Trim();
        var calendar = await dbContext.HolidayCalendars
            .AsNoTracking()
            .Where(c => c.ReferenceId == calendarRefId)
            .Select(c => new { c.Id, c.ReferenceId, c.IsActive })
            .FirstOrDefaultAsync(cancellationToken)
            .ConfigureAwait(false);

        if (calendar is null || !calendar.IsActive)
        {
            return [];
        }

        if (cache is null)
        {
            return await LoadRangeAsync(dbContext, calendar.Id, calendar.ReferenceId, query.FromDate, query.ToDate, cancellationToken).ConfigureAwait(false);
        }

        string tenantId = HolidayCacheKeys.ResolveTenantId(tenantAccessor);
        string cacheKey = HolidayCacheKeys.RangeKey(tenantId, calendar.Id, query.FromDate, query.ToDate);
        string tag = HolidayCacheKeys.CalendarTag(tenantId, calendar.Id);

        return await cache.GetOrCreateAsync(
            cacheKey,
            async ct => await LoadRangeAsync(dbContext, calendar.Id, calendar.ReferenceId, query.FromDate, query.ToDate, ct).ConfigureAwait(false),
            options: null,
            tags: [tag],
            cancellationToken: cancellationToken).ConfigureAwait(false);
    }

    private static async ValueTask<IReadOnlyList<HolidayEntryDto>> LoadRangeAsync(
        MasterDataDbContext dbContext,
        Guid calendarId,
        string calendarRefId,
        DateOnly fromDate,
        DateOnly toDate,
        CancellationToken cancellationToken)
    {
        var entries = await dbContext.HolidayEntries
            .AsNoTracking()
            .Where(e =>
                e.HolidayCalendarId == calendarId &&
                e.HolidayDate >= fromDate &&
                e.HolidayDate <= toDate)
            .OrderBy(e => e.HolidayDate)
            .ToListAsync(cancellationToken)
            .ConfigureAwait(false);

        return entries.Select(e => HolidayMappings.ToEntryDto(e, calendarRefId)).ToList();
    }
}

public sealed class GetHolidaysInRangeQueryValidator : AbstractValidator<GetHolidaysInRangeQuery>
{
    public GetHolidaysInRangeQueryValidator()
    {
        RuleFor(x => x.HolidayCalendarRefId).NotEmpty();
        RuleFor(x => x.ToDate).GreaterThanOrEqualTo(x => x.FromDate)
            .WithMessage("ToDate must be greater than or equal to FromDate.");
    }
}

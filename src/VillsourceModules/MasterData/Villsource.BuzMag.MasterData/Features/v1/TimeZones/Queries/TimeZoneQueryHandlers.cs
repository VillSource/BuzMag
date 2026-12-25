using FluentValidation;
using FSH.Framework.Core.Exceptions;
using FSH.Framework.Shared.Persistence;
using Mediator;
using Microsoft.EntityFrameworkCore;
using Villsource.BuzMag.MasterData.Contracts.Dtos.TimeZones;
using Villsource.BuzMag.MasterData.Contracts.v1.TimeZones;
using Villsource.BuzMag.MasterData.Data;
using Villsource.BuzMag.MasterData.Domain.TimeZones;
using Villsource.BuzMag.MasterData.Features.v1.Common;

namespace Villsource.BuzMag.MasterData.Features.v1.TimeZones.Queries;

internal static class TimeZoneMappings
{
    internal static readonly SortColumnMap<IsoTimeZone> SortMap = new SortColumnMap<IsoTimeZone>()
        .Add("code", t => t.Code)
        .Add("name", t => t.Name)
        .Add("internationalName", t => t.InternationalName)
        .Add("countryCode", t => t.CountryCode)
        .Add("windowsId", t => t.WindowsId)
        .Add("baseUtcOffsetMinutes", t => t.BaseUtcOffsetMinutes)
        .Add("supportsDaylightSaving", t => t.SupportsDaylightSaving)
        .Add("sortOrder", t => t.SortOrder)
        .Add("isActive", t => t.IsActive);

    internal static TimeZoneDto ToDto(IsoTimeZone t) => new(
        t.Code,
        t.WindowsId,
        t.CountryCode,
        t.Name,
        t.InternationalName,
        t.StandardAbbreviation,
        t.DaylightAbbreviation,
        t.BaseUtcOffsetMinutes,
        t.UtcOffsetLabel,
        t.SupportsDaylightSaving,
        t.SortOrder,
        t.IsSystemSeeded,
        t.IsActive);
}

public sealed class GetTimeZoneByCodeQueryHandler(MasterDataDbContext dbContext)
    : IQueryHandler<GetTimeZoneByCodeQuery, TimeZoneDto>
{
    public async ValueTask<TimeZoneDto> Handle(GetTimeZoneByCodeQuery query, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(query);
        string code = query.Code.Trim();
        var entity = await dbContext.TimeZones.AsNoTracking()
            .FirstOrDefaultAsync(
                MasterDataQueryHelpers.UseILike(dbContext)
                    ? t => EF.Functions.ILike(t.Code, code)
                    : t => string.Equals(t.Code, code, StringComparison.OrdinalIgnoreCase),
                cancellationToken)
            .ConfigureAwait(false)
            ?? throw new NotFoundException($"Time zone '{code}' was not found.");

        return TimeZoneMappings.ToDto(entity);
    }
}

public sealed class SearchTimeZonesQueryHandler(MasterDataDbContext dbContext)
    : IQueryHandler<SearchTimeZonesQuery, PagedResponse<TimeZoneDto>>
{
    public async ValueTask<PagedResponse<TimeZoneDto>> Handle(SearchTimeZonesQuery query, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(query);
        var (page, size) = MasterDataQueryHelpers.NormalizePage(query.PageNumber, query.PageSize);

        var q = dbContext.TimeZones.AsNoTracking().AsQueryable();
        if (query.IsActive.HasValue) q = q.Where(t => t.IsActive == query.IsActive.Value);
        if (query.SupportsDaylightSaving.HasValue) q = q.Where(t => t.SupportsDaylightSaving == query.SupportsDaylightSaving.Value);
        if (query.BaseUtcOffsetMinutes.HasValue) q = q.Where(t => t.BaseUtcOffsetMinutes == query.BaseUtcOffsetMinutes.Value);
        if (!string.IsNullOrWhiteSpace(query.CountryCode))
        {
            string cc = query.CountryCode.Trim().ToUpperInvariant();
            q = q.Where(t => t.CountryCode == cc);
        }

        if (!string.IsNullOrWhiteSpace(query.Keyword))
        {
            string kw = query.Keyword.Trim();
            q = MasterDataQueryHelpers.UseILike(dbContext)
                ? q.Where(t =>
                    EF.Functions.ILike(t.Code, $"%{kw}%")
                    || EF.Functions.ILike(t.Name, $"%{kw}%")
                    || EF.Functions.ILike(t.InternationalName, $"%{kw}%")
                    || (t.WindowsId != null && EF.Functions.ILike(t.WindowsId, $"%{kw}%"))
                    || EF.Functions.ILike(t.UtcOffsetLabel, $"%{kw}%")
                    || (t.StandardAbbreviation != null && EF.Functions.ILike(t.StandardAbbreviation, $"%{kw}%"))
                    || (t.CountryCode != null && EF.Functions.ILike(t.CountryCode, $"%{kw}%")))
                : q.Where(t =>
                    t.Code.Contains(kw, StringComparison.OrdinalIgnoreCase)
                    || t.Name.Contains(kw, StringComparison.OrdinalIgnoreCase)
                    || t.InternationalName.Contains(kw, StringComparison.OrdinalIgnoreCase)
                    || (t.WindowsId != null && t.WindowsId.Contains(kw, StringComparison.OrdinalIgnoreCase))
                    || t.UtcOffsetLabel.Contains(kw, StringComparison.OrdinalIgnoreCase)
                    || (t.StandardAbbreviation != null && t.StandardAbbreviation.Contains(kw, StringComparison.OrdinalIgnoreCase))
                    || (t.CountryCode != null && t.CountryCode.Contains(kw, StringComparison.OrdinalIgnoreCase)));
        }

        long total = await q.LongCountAsync(cancellationToken).ConfigureAwait(false);
        var ordered = TimeZoneMappings.SortMap.Apply(
            q,
            query.Sort,
            s => s.OrderBy(t => t.SortOrder).ThenBy(t => t.BaseUtcOffsetMinutes).ThenBy(t => t.Code));
        var items = await ordered.Skip((page - 1) * size).Take(size).ToListAsync(cancellationToken).ConfigureAwait(false);

        return MasterDataQueryHelpers.BuildPagedResponse(items.Select(TimeZoneMappings.ToDto).ToList(), page, size, total);
    }
}

public sealed class SearchTimeZonesQueryValidator : AbstractValidator<SearchTimeZonesQuery>
{
    public SearchTimeZonesQueryValidator()
    {
        RuleFor(x => x.PageNumber).GreaterThanOrEqualTo(1);
        RuleFor(x => x.PageSize).InclusiveBetween(1, 200);
        RuleFor(x => x.BaseUtcOffsetMinutes).InclusiveBetween(-720, 840)
            .When(x => x.BaseUtcOffsetMinutes.HasValue);
    }
}

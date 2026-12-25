using FluentValidation;
using FSH.Framework.Shared.Persistence;
using Mediator;
using Microsoft.EntityFrameworkCore;
using Villsource.BuzMag.MasterData.Contracts.v1.LookupOptions.Queries;
using Villsource.BuzMag.MasterData.Data;
using Villsource.BuzMag.MasterData.Features.v1.Common;
using Villsource.BuzMag.MasterData.Features.v1.Holidays.Queries;
using Villsource.ObjectValue;

namespace Villsource.BuzMag.MasterData.Features.v1.LookupOptions.Queries;

public sealed class GetHolidayCalendarLookupOptionsQueryHandler(MasterDataDbContext dbContext)
    : IRequestHandler<GetHolidayCalendarLookupOptionsQuery, PagedResponse<UnifiedOptionItemDto>>
{
    public async ValueTask<PagedResponse<UnifiedOptionItemDto>> Handle(
        GetHolidayCalendarLookupOptionsQuery request,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(request);
        var (page, size) = MasterDataQueryHelpers.NormalizePage(request.PageNumber, request.PageSize);
        var src = dbContext.HolidayCalendars.AsNoTracking().AsQueryable();

        if (request.IsActive.HasValue)
        {
            src = src.Where(x => x.IsActive == request.IsActive.Value);
        }

        if (request.IsSystemTemplate.HasValue)
        {
            src = src.Where(x => x.IsSystemTemplate == request.IsSystemTemplate.Value);
        }

        if (!string.IsNullOrWhiteSpace(request.CountryCode))
        {
            string cc = request.CountryCode.Trim().ToUpperInvariant();
            src = src.Where(x => x.CountryCode == cc);
        }

        if (!string.IsNullOrWhiteSpace(request.Keyword))
        {
            string kw = request.Keyword.Trim();
            src = MasterDataQueryHelpers.UseILike(dbContext)
                ? src.Where(x =>
                    EF.Functions.ILike(x.Code, $"%{kw}%") ||
                    EF.Functions.ILike(x.Name, $"%{kw}%") ||
                    EF.Functions.ILike(x.InternationalName, $"%{kw}%"))
                : src.Where(x =>
                    x.Code.Contains(kw, StringComparison.OrdinalIgnoreCase) ||
                    x.Name.Contains(kw, StringComparison.OrdinalIgnoreCase) ||
                    x.InternationalName.Contains(kw, StringComparison.OrdinalIgnoreCase));
        }

        long total = await src.LongCountAsync(cancellationToken).ConfigureAwait(false);
        var ordered = HolidayMappings.SortMap.Apply(src, request.Sort, s => s.OrderBy(x => x.Code));
        var rows = await ordered.Skip((page - 1) * size).Take(size)
            .Select(x => new
            {
                x.ReferenceId,
                x.Code,
                x.Name,
                x.InternationalName,
                x.CountryCode,
                x.IsSystemTemplate,
                x.IsActive
            })
            .ToListAsync(cancellationToken)
            .ConfigureAwait(false);

        return MasterDataQueryHelpers.BuildPagedResponse(rows.Select(x => new UnifiedOptionItemDto(
            x.ReferenceId,
            $"{x.Code} - {x.Name}",
            x.InternationalName,
            !x.IsActive,
            new Dictionary<string, object>
            {
                ["refId"] = x.ReferenceId,
                ["code"] = x.Code,
                ["internationalName"] = x.InternationalName,
                ["countryCode"] = x.CountryCode,
                ["isSystemTemplate"] = x.IsSystemTemplate,
                ["isActive"] = x.IsActive
            })).ToList(), page, size, total);
    }
}

public sealed class GetHolidayCalendarLookupOptionsQueryValidator : AbstractValidator<GetHolidayCalendarLookupOptionsQuery>
{
    public GetHolidayCalendarLookupOptionsQueryValidator()
    {
        RuleFor(x => x.PageNumber).GreaterThanOrEqualTo(1);
        RuleFor(x => x.PageSize).InclusiveBetween(1, 200);
        RuleFor(x => x.CountryCode).Length(2).Matches("^[A-Za-z]{2}$")
            .When(x => !string.IsNullOrWhiteSpace(x.CountryCode));
    }
}

using FluentValidation;
using FSH.Framework.Core.Exceptions;
using FSH.Framework.Shared.Persistence;
using Mediator;
using Microsoft.EntityFrameworkCore;
using Villsource.BuzMag.MasterData.Contracts.Dtos.Currencies;
using Villsource.BuzMag.MasterData.Contracts.v1.Currencies;
using Villsource.BuzMag.MasterData.Data;
using Villsource.BuzMag.MasterData.Domain.Currencies;
using Villsource.BuzMag.MasterData.Features.v1.Common;

namespace Villsource.BuzMag.MasterData.Features.v1.Currencies.Queries;

internal static class CurrencyMappings
{
    internal static readonly SortColumnMap<Currency> SortMap = new SortColumnMap<Currency>()
        .Add("code", c => c.Code)
        .Add("name", c => c.Name)
        .Add("internationalName", c => c.InternationalName)
        .Add("sortOrder", c => c.SortOrder)
        .Add("isActive", c => c.IsActive);

    internal static CurrencyDto ToDto(Currency c) => new(
        c.Code, c.NumericCode, c.Name, c.InternationalName, c.Symbol,
        c.SymbolBeforeAmount, c.DecimalPlaces, c.RoundingMode.Key, c.CashRoundingIncrement,
        c.SortOrder, c.IsSystemSeeded, c.IsActive);
}

public sealed class GetCurrencyByCodeQueryHandler(MasterDataDbContext dbContext)
    : IQueryHandler<GetCurrencyByCodeQuery, CurrencyDto>
{
    public async ValueTask<CurrencyDto> Handle(GetCurrencyByCodeQuery query, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(query);
        string code = query.Code.Trim().ToUpperInvariant();
        var entity = await dbContext.Currencies.AsNoTracking()
            .FirstOrDefaultAsync(c => c.Code == code, cancellationToken)
            .ConfigureAwait(false)
            ?? throw new NotFoundException($"Currency '{code}' was not found.");
        return CurrencyMappings.ToDto(entity);
    }
}

public sealed class SearchCurrenciesQueryHandler(MasterDataDbContext dbContext)
    : IQueryHandler<SearchCurrenciesQuery, PagedResponse<CurrencyDto>>
{
    public async ValueTask<PagedResponse<CurrencyDto>> Handle(SearchCurrenciesQuery query, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(query);
        var (page, size) = MasterDataQueryHelpers.NormalizePage(query.PageNumber, query.PageSize);

        var q = dbContext.Currencies.AsNoTracking().AsQueryable();
        if (query.IsActive.HasValue) q = q.Where(c => c.IsActive == query.IsActive.Value);
        if (!string.IsNullOrWhiteSpace(query.Keyword))
        {
            string kw = query.Keyword.Trim();
            q = MasterDataQueryHelpers.UseILike(dbContext)
                ? q.Where(c => EF.Functions.ILike(c.Code, $"%{kw}%") || EF.Functions.ILike(c.Name, $"%{kw}%") || EF.Functions.ILike(c.InternationalName, $"%{kw}%"))
                : q.Where(c => c.Code.Contains(kw, StringComparison.OrdinalIgnoreCase) || c.Name.Contains(kw, StringComparison.OrdinalIgnoreCase) || c.InternationalName.Contains(kw, StringComparison.OrdinalIgnoreCase));
        }

        long total = await q.LongCountAsync(cancellationToken).ConfigureAwait(false);
        var ordered = CurrencyMappings.SortMap.Apply(q, query.Sort, s => s.OrderBy(c => c.SortOrder).ThenBy(c => c.Code));
        var items = await ordered
            .Skip((page - 1) * size).Take(size)
            .ToListAsync(cancellationToken).ConfigureAwait(false);

        return MasterDataQueryHelpers.BuildPagedResponse(items.Select(CurrencyMappings.ToDto).ToList(), page, size, total);
    }
}

public sealed class SearchCurrenciesQueryValidator : AbstractValidator<SearchCurrenciesQuery>
{
    public SearchCurrenciesQueryValidator()
    {
        RuleFor(x => x.PageNumber).GreaterThanOrEqualTo(1);
        RuleFor(x => x.PageSize).InclusiveBetween(1, 200);
    }
}

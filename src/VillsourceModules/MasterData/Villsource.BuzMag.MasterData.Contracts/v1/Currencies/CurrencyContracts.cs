using FSH.Framework.Shared.Persistence;
using Mediator;
using Villsource.BuzMag.MasterData.Contracts.Dtos.Currencies;

namespace Villsource.BuzMag.MasterData.Contracts.v1.Currencies;

public sealed record GetCurrencyByCodeQuery(string Code) : IQuery<CurrencyDto>;

public sealed record SearchCurrenciesQuery(
    int PageNumber = 1,
    int PageSize = 20,
    string? Keyword = null,
    bool? IsActive = null,
    string? Sort = null) : IQuery<PagedResponse<CurrencyDto>>;

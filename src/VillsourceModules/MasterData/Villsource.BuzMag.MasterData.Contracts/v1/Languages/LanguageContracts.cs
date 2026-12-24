using FSH.Framework.Shared.Persistence;
using Mediator;
using Villsource.BuzMag.MasterData.Contracts.Dtos.Languages;

namespace Villsource.BuzMag.MasterData.Contracts.v1.Languages;

public sealed record GetLanguageByCodeQuery(string Code) : IQuery<LanguageDto>;

public sealed record SearchLanguagesQuery(
    int PageNumber = 1,
    int PageSize = 20,
    string? Keyword = null,
    bool? IsRightToLeft = null,
    bool? IsActive = null,
    string? Sort = null) : IQuery<PagedResponse<LanguageDto>>;

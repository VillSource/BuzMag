using FluentValidation;
using FSH.Framework.Core.Exceptions;
using FSH.Framework.Shared.Persistence;
using Mediator;
using Microsoft.EntityFrameworkCore;
using Villsource.BuzMag.MasterData.Contracts.Dtos.Languages;
using Villsource.BuzMag.MasterData.Contracts.v1.Languages;
using Villsource.BuzMag.MasterData.Data;
using Villsource.BuzMag.MasterData.Domain.Languages;
using Villsource.BuzMag.MasterData.Features.v1.Common;

namespace Villsource.BuzMag.MasterData.Features.v1.Languages.Queries;

internal static class LanguageMappings
{
    internal static readonly SortColumnMap<Language> SortMap = new SortColumnMap<Language>()
        .Add("code", l => l.Code)
        .Add("name", l => l.Name)
        .Add("internationalName", l => l.InternationalName)
        .Add("nativeName", l => l.NativeName)
        .Add("isRightToLeft", l => l.IsRightToLeft)
        .Add("sortOrder", l => l.SortOrder)
        .Add("isActive", l => l.IsActive);

    internal static LanguageDto ToDto(Language l) => new(
        l.Code, l.Part2BCode, l.Part2TCode, l.Name, l.InternationalName,
        l.NativeName, l.IsRightToLeft, l.SortOrder, l.IsSystemSeeded, l.IsActive);
}

public sealed class GetLanguageByCodeQueryHandler(MasterDataDbContext dbContext)
    : IQueryHandler<GetLanguageByCodeQuery, LanguageDto>
{
    public async ValueTask<LanguageDto> Handle(GetLanguageByCodeQuery query, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(query);
        string code = Language.NormalizeIsoCode(query.Code);
        var entity = await dbContext.Languages.AsNoTracking()
            .FirstOrDefaultAsync(l => l.Code == code, cancellationToken)
            .ConfigureAwait(false)
            ?? throw new NotFoundException($"Language '{code}' was not found.");
        return LanguageMappings.ToDto(entity);
    }
}

public sealed class SearchLanguagesQueryHandler(MasterDataDbContext dbContext)
    : IQueryHandler<SearchLanguagesQuery, PagedResponse<LanguageDto>>
{
    public async ValueTask<PagedResponse<LanguageDto>> Handle(SearchLanguagesQuery query, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(query);
        var (page, size) = MasterDataQueryHelpers.NormalizePage(query.PageNumber, query.PageSize);

        var q = dbContext.Languages.AsNoTracking().AsQueryable();
        if (query.IsActive.HasValue) q = q.Where(l => l.IsActive == query.IsActive.Value);
        if (query.IsRightToLeft.HasValue) q = q.Where(l => l.IsRightToLeft == query.IsRightToLeft.Value);
        if (!string.IsNullOrWhiteSpace(query.Keyword))
        {
            string kw = query.Keyword.Trim();
            q = MasterDataQueryHelpers.UseILike(dbContext)
                ? q.Where(l => EF.Functions.ILike(l.Code, $"%{kw}%") || EF.Functions.ILike(l.Name, $"%{kw}%") || EF.Functions.ILike(l.InternationalName, $"%{kw}%"))
                : q.Where(l => l.Code.Contains(kw, StringComparison.OrdinalIgnoreCase) || l.Name.Contains(kw, StringComparison.OrdinalIgnoreCase) || l.InternationalName.Contains(kw, StringComparison.OrdinalIgnoreCase));
        }

        long total = await q.LongCountAsync(cancellationToken).ConfigureAwait(false);
        var ordered = LanguageMappings.SortMap.Apply(q, query.Sort, s => s.OrderBy(l => l.SortOrder).ThenBy(l => l.Code));
        var items = await ordered.Skip((page - 1) * size).Take(size).ToListAsync(cancellationToken).ConfigureAwait(false);

        return MasterDataQueryHelpers.BuildPagedResponse(items.Select(LanguageMappings.ToDto).ToList(), page, size, total);
    }
}

public sealed class SearchLanguagesQueryValidator : AbstractValidator<SearchLanguagesQuery>
{
    public SearchLanguagesQueryValidator()
    {
        RuleFor(x => x.PageNumber).GreaterThanOrEqualTo(1);
        RuleFor(x => x.PageSize).InclusiveBetween(1, 200);
    }
}

using FluentValidation;
using FSH.Framework.Core.Exceptions;
using FSH.Framework.Shared.Persistence;
using Mediator;
using Microsoft.EntityFrameworkCore;
using Villsource.BuzMag.MasterData.Contracts.Constants;
using Villsource.BuzMag.MasterData.Contracts.Dtos.PaymentMethods;
using Villsource.BuzMag.MasterData.Contracts.v1.PaymentMethods;
using Villsource.BuzMag.MasterData.Data;
using Villsource.BuzMag.MasterData.Domain.PaymentMethods;
using Villsource.BuzMag.MasterData.Features.v1.Common;

namespace Villsource.BuzMag.MasterData.Features.v1.PaymentMethods.Queries;

internal static class PaymentMethodMappings
{
    internal static readonly SortColumnMap<PaymentMethod> SortMap = new SortColumnMap<PaymentMethod>()
        .Add("code", p => p.Code)
        .Add("name", p => p.Name)
        .Add("internationalName", p => p.InternationalName)
        .Add("category", p => p.Category)
        .Add("surchargePercent", p => p.SurchargePercent)
        .Add("sortOrder", p => p.SortOrder)
        .Add("isDefault", p => p.IsDefault)
        .Add("isActive", p => p.IsActive);

    internal static PaymentMethodDto ToDto(PaymentMethod p) => new(
        p.Code, p.Name, p.InternationalName, p.Category.Key,
        p.RequiresBankAccount, p.RequiresReferenceNumber, p.RequiresChequeDate,
        p.SurchargePercent, p.IsDefault, p.SortOrder, p.IsSystemSeeded, p.IsActive);
}

public sealed class GetPaymentMethodByCodeQueryHandler(MasterDataDbContext dbContext) : IQueryHandler<GetPaymentMethodByCodeQuery, PaymentMethodDto>
{
    public async ValueTask<PaymentMethodDto> Handle(GetPaymentMethodByCodeQuery query, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(query);
        string code = query.Code.Trim().ToUpperInvariant();
        var e = await dbContext.PaymentMethods.AsNoTracking().FirstOrDefaultAsync(p => p.Code == code, cancellationToken).ConfigureAwait(false)
            ?? throw new NotFoundException($"Payment method '{code}' was not found.");
        return PaymentMethodMappings.ToDto(e);
    }
}

public sealed class SearchPaymentMethodsQueryHandler(MasterDataDbContext dbContext) : IQueryHandler<SearchPaymentMethodsQuery, PagedResponse<PaymentMethodDto>>
{
    public async ValueTask<PagedResponse<PaymentMethodDto>> Handle(SearchPaymentMethodsQuery query, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(query);
        var (page, size) = MasterDataQueryHelpers.NormalizePage(query.PageNumber, query.PageSize);
        var src = dbContext.PaymentMethods.AsNoTracking().AsQueryable();
        if (!string.IsNullOrWhiteSpace(query.Category)) { var cat = PaymentMethodCategory.FromKey(query.Category); src = src.Where(p => p.Category == cat); }
        if (query.RequiresBankAccount.HasValue) src = src.Where(p => p.RequiresBankAccount == query.RequiresBankAccount.Value);
        if (query.IsActive.HasValue) src = src.Where(p => p.IsActive == query.IsActive.Value);
        if (!string.IsNullOrWhiteSpace(query.Keyword))
        {
            string kw = query.Keyword.Trim();
            src = MasterDataQueryHelpers.UseILike(dbContext)
                ? src.Where(p => EF.Functions.ILike(p.Code, $"%{kw}%") || EF.Functions.ILike(p.Name, $"%{kw}%") || EF.Functions.ILike(p.InternationalName, $"%{kw}%"))
                : src.Where(p => p.Code.Contains(kw, StringComparison.OrdinalIgnoreCase) || p.Name.Contains(kw, StringComparison.OrdinalIgnoreCase) || p.InternationalName.Contains(kw, StringComparison.OrdinalIgnoreCase));
        }

        long total = await src.LongCountAsync(cancellationToken).ConfigureAwait(false);
        var ordered = PaymentMethodMappings.SortMap.Apply(src, query.Sort, s => s.OrderBy(p => p.SortOrder).ThenBy(p => p.Code));
        var items = await ordered.Skip((page - 1) * size).Take(size).ToListAsync(cancellationToken).ConfigureAwait(false);
        return MasterDataQueryHelpers.BuildPagedResponse(items.Select(PaymentMethodMappings.ToDto).ToList(), page, size, total);
    }
}

public sealed class SearchPaymentMethodsQueryValidator : AbstractValidator<SearchPaymentMethodsQuery>
{
    public SearchPaymentMethodsQueryValidator()
    {
        RuleFor(x => x.PageNumber).GreaterThanOrEqualTo(1);
        RuleFor(x => x.PageSize).InclusiveBetween(1, 200);
        RuleFor(x => x.Category).Must(PaymentMethodCategory.IsValidKey!)
            .When(x => !string.IsNullOrWhiteSpace(x.Category));
    }
}

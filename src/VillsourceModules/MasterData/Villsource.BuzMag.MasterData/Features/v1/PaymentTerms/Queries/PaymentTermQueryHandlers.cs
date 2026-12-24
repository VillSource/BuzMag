using FluentValidation;
using FSH.Framework.Core.Exceptions;
using FSH.Framework.Shared.Persistence;
using Mediator;
using Microsoft.EntityFrameworkCore;
using Villsource.BuzMag.MasterData.Contracts.Dtos.PaymentTerms;
using Villsource.BuzMag.MasterData.Contracts.Services;
using Villsource.BuzMag.MasterData.Contracts.v1.PaymentTerms;
using Villsource.BuzMag.MasterData.Data;
using Villsource.BuzMag.MasterData.Domain.PaymentTerms;
using Villsource.BuzMag.MasterData.Features.v1.Common;

namespace Villsource.BuzMag.MasterData.Features.v1.PaymentTerms.Queries;

internal static class PaymentTermMappings
{
    internal static readonly SortColumnMap<PaymentTerm> SortMap = new SortColumnMap<PaymentTerm>()
        .Add("code", p => p.Code)
        .Add("name", p => p.Name)
        .Add("internationalName", p => p.InternationalName)
        .Add("netDays", p => p.NetDays)
        .Add("discountPercent", p => p.DiscountPercent)
        .Add("sortOrder", p => p.SortOrder)
        .Add("isDefault", p => p.IsDefault)
        .Add("isActive", p => p.IsActive);

    internal static PaymentTermDto ToDto(PaymentTerm p) => new(
        p.Code, p.Name, p.InternationalName, p.NetDays, p.EndOfMonth,
        p.CutoffDayOfMonth, p.DiscountPercent, p.DiscountDays, p.IsCashOnDelivery,
        p.IsDefault, p.SortOrder, p.IsSystemSeeded, p.IsActive);
}

public sealed class GetPaymentTermByCodeQueryHandler(MasterDataDbContext dbContext) : IQueryHandler<GetPaymentTermByCodeQuery, PaymentTermDto>
{
    public async ValueTask<PaymentTermDto> Handle(GetPaymentTermByCodeQuery query, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(query);
        string code = query.Code.Trim().ToUpperInvariant();
        var e = await dbContext.PaymentTerms.AsNoTracking().FirstOrDefaultAsync(p => p.Code == code, cancellationToken).ConfigureAwait(false)
            ?? throw new NotFoundException($"Payment term '{code}' was not found.");
        return PaymentTermMappings.ToDto(e);
    }
}

public sealed class CalculatePaymentTermScheduleQueryHandler(IPaymentTermCalculator calc) : IQueryHandler<CalculatePaymentTermScheduleQuery, PaymentTermScheduleDto>
{
    public ValueTask<PaymentTermScheduleDto> Handle(CalculatePaymentTermScheduleQuery query, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(query);
        return calc.CalculateScheduleAsync(query.PaymentTermCode, query.DocumentDate, query.Amount, cancellationToken);
    }
}

public sealed class CalculatePaymentTermScheduleQueryValidator : AbstractValidator<CalculatePaymentTermScheduleQuery>
{
    public CalculatePaymentTermScheduleQueryValidator()
    {
        RuleFor(x => x.PaymentTermCode).NotEmpty().MaximumLength(30);
        RuleFor(x => x.Amount).GreaterThanOrEqualTo(0m).When(x => x.Amount.HasValue);
    }
}

public sealed class SearchPaymentTermsQueryHandler(MasterDataDbContext dbContext) : IQueryHandler<SearchPaymentTermsQuery, PagedResponse<PaymentTermDto>>
{
    public async ValueTask<PagedResponse<PaymentTermDto>> Handle(SearchPaymentTermsQuery query, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(query);
        var (page, size) = MasterDataQueryHelpers.NormalizePage(query.PageNumber, query.PageSize);
        var src = dbContext.PaymentTerms.AsNoTracking().AsQueryable();
        if (query.IsCashOnDelivery.HasValue) src = src.Where(p => p.IsCashOnDelivery == query.IsCashOnDelivery.Value);
        if (query.IsActive.HasValue) src = src.Where(p => p.IsActive == query.IsActive.Value);
        if (!string.IsNullOrWhiteSpace(query.Keyword))
        {
            string kw = query.Keyword.Trim();
            src = MasterDataQueryHelpers.UseILike(dbContext)
                ? src.Where(p => EF.Functions.ILike(p.Code, $"%{kw}%") || EF.Functions.ILike(p.Name, $"%{kw}%") || EF.Functions.ILike(p.InternationalName, $"%{kw}%"))
                : src.Where(p => p.Code.Contains(kw, StringComparison.OrdinalIgnoreCase) || p.Name.Contains(kw, StringComparison.OrdinalIgnoreCase) || p.InternationalName.Contains(kw, StringComparison.OrdinalIgnoreCase));
        }

        long total = await src.LongCountAsync(cancellationToken).ConfigureAwait(false);
        var ordered = PaymentTermMappings.SortMap.Apply(src, query.Sort, s => s.OrderBy(p => p.SortOrder).ThenBy(p => p.Code));
        var items = await ordered.Skip((page - 1) * size).Take(size).ToListAsync(cancellationToken).ConfigureAwait(false);
        return MasterDataQueryHelpers.BuildPagedResponse(items.Select(PaymentTermMappings.ToDto).ToList(), page, size, total);
    }
}

public sealed class SearchPaymentTermsQueryValidator : AbstractValidator<SearchPaymentTermsQuery>
{
    public SearchPaymentTermsQueryValidator()
    {
        RuleFor(x => x.PageNumber).GreaterThanOrEqualTo(1);
        RuleFor(x => x.PageSize).InclusiveBetween(1, 200);
    }
}

using FluentValidation;
using FSH.Framework.Shared.Persistence;
using Mediator;
using Microsoft.EntityFrameworkCore;
using Villsource.BuzMag.MasterData.Contracts.Constants;
using Villsource.BuzMag.MasterData.Contracts.v1.LookupOptions.Queries;
using Villsource.BuzMag.MasterData.Data;
using Villsource.BuzMag.MasterData.Features.v1.Common;
using Villsource.BuzMag.MasterData.Features.v1.PaymentMethods.Queries;
using Villsource.BuzMag.MasterData.Features.v1.PaymentTerms.Queries;
using Villsource.BuzMag.MasterData.Features.v1.TaxCodes.Queries;
using Villsource.ObjectValue;

namespace Villsource.BuzMag.MasterData.Features.v1.LookupOptions.Queries;

public sealed class GetTaxCodeLookupOptionsQueryHandler(MasterDataDbContext dbContext)
    : IRequestHandler<GetTaxCodeLookupOptionsQuery, PagedResponse<UnifiedOptionItemDto>>
{
    public async ValueTask<PagedResponse<UnifiedOptionItemDto>> Handle(GetTaxCodeLookupOptionsQuery request, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(request);
        var (page, size) = MasterDataQueryHelpers.NormalizePage(request.PageNumber, request.PageSize);
        var src = dbContext.TaxCodes.AsNoTracking().AsQueryable();
        if (request.IsActive.HasValue) src = src.Where(x => x.IsActive == request.IsActive.Value);
        if (!string.IsNullOrWhiteSpace(request.TaxType)) { var tt = TaxType.FromKey(request.TaxType); src = src.Where(x => x.TaxType == tt); }
        if (request.IsInclusive.HasValue) src = src.Where(x => x.IsInclusive == request.IsInclusive.Value);
        if (request.EffectiveOn.HasValue)
        {
            var dt = request.EffectiveOn.Value;
            src = src.Where(x => (!x.EffectiveFrom.HasValue || x.EffectiveFrom.Value <= dt) && (!x.EffectiveTo.HasValue || x.EffectiveTo.Value >= dt));
        }

        if (!string.IsNullOrWhiteSpace(request.Keyword))
        {
            string kw = request.Keyword.Trim();
            src = MasterDataQueryHelpers.UseILike(dbContext)
                ? src.Where(x => EF.Functions.ILike(x.Code, $"%{kw}%") || EF.Functions.ILike(x.Name, $"%{kw}%") || EF.Functions.ILike(x.InternationalName, $"%{kw}%"))
                : src.Where(x => x.Code.Contains(kw, StringComparison.OrdinalIgnoreCase) || x.Name.Contains(kw, StringComparison.OrdinalIgnoreCase) || x.InternationalName.Contains(kw, StringComparison.OrdinalIgnoreCase));
        }

        long total = await src.LongCountAsync(cancellationToken).ConfigureAwait(false);
        var ordered = TaxCodeMappings.SortMap.Apply(src, request.Sort, s => s.OrderBy(x => x.SortOrder).ThenBy(x => x.Code));
        var rows = await ordered.Skip((page - 1) * size).Take(size)
            .Select(x => new
            {
                x.Code,
                x.Name,
                x.InternationalName,
                TaxTypeKey = x.TaxType.Key,
                x.Rate,
                x.IsInclusive,
                x.IsRecoverable,
                x.IsDefault,
                x.IsActive
            })
            .ToListAsync(cancellationToken)
            .ConfigureAwait(false);

        return MasterDataQueryHelpers.BuildPagedResponse(rows.Select(x => new UnifiedOptionItemDto(
            x.Code, $"{x.Code} - {x.Name}", x.InternationalName, !x.IsActive,
            new Dictionary<string, object>
            {
                ["code"] = x.Code,
                ["internationalName"] = x.InternationalName,
                ["taxType"] = x.TaxTypeKey,
                ["rate"] = x.Rate,
                ["isInclusive"] = x.IsInclusive,
                ["isRecoverable"] = x.IsRecoverable,
                ["isDefault"] = x.IsDefault,
                ["isActive"] = x.IsActive
            })).ToList(), page, size, total);
    }
}

public sealed class GetTaxCodeLookupOptionsQueryValidator : AbstractValidator<GetTaxCodeLookupOptionsQuery>
{
    public GetTaxCodeLookupOptionsQueryValidator()
    {
        RuleFor(x => x.PageNumber).GreaterThanOrEqualTo(1);
        RuleFor(x => x.PageSize).InclusiveBetween(1, 200);
        RuleFor(x => x.TaxType).Must(TaxType.IsValidKey!)
            .When(x => !string.IsNullOrWhiteSpace(x.TaxType));
    }
}

public sealed class GetPaymentTermLookupOptionsQueryHandler(MasterDataDbContext dbContext)
    : IRequestHandler<GetPaymentTermLookupOptionsQuery, PagedResponse<UnifiedOptionItemDto>>
{
    public async ValueTask<PagedResponse<UnifiedOptionItemDto>> Handle(GetPaymentTermLookupOptionsQuery request, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(request);
        var (page, size) = MasterDataQueryHelpers.NormalizePage(request.PageNumber, request.PageSize);
        var src = dbContext.PaymentTerms.AsNoTracking().AsQueryable();
        if (request.IsActive.HasValue) src = src.Where(x => x.IsActive == request.IsActive.Value);
        if (request.IsCashOnDelivery.HasValue) src = src.Where(x => x.IsCashOnDelivery == request.IsCashOnDelivery.Value);
        if (!string.IsNullOrWhiteSpace(request.Keyword))
        {
            string kw = request.Keyword.Trim();
            src = MasterDataQueryHelpers.UseILike(dbContext)
                ? src.Where(x => EF.Functions.ILike(x.Code, $"%{kw}%") || EF.Functions.ILike(x.Name, $"%{kw}%") || EF.Functions.ILike(x.InternationalName, $"%{kw}%"))
                : src.Where(x => x.Code.Contains(kw, StringComparison.OrdinalIgnoreCase) || x.Name.Contains(kw, StringComparison.OrdinalIgnoreCase) || x.InternationalName.Contains(kw, StringComparison.OrdinalIgnoreCase));
        }

        long total = await src.LongCountAsync(cancellationToken).ConfigureAwait(false);
        var ordered = PaymentTermMappings.SortMap.Apply(src, request.Sort, s => s.OrderBy(x => x.SortOrder).ThenBy(x => x.Code));
        var rows = await ordered.Skip((page - 1) * size).Take(size)
            .Select(x => new
            {
                x.Code,
                x.Name,
                x.InternationalName,
                x.NetDays,
                x.EndOfMonth,
                x.DiscountPercent,
                x.DiscountDays,
                x.IsDefault,
                x.IsActive
            })
            .ToListAsync(cancellationToken)
            .ConfigureAwait(false);

        return MasterDataQueryHelpers.BuildPagedResponse(rows.Select(x => new UnifiedOptionItemDto(
            x.Code, $"{x.Code} - {x.Name}", x.InternationalName, !x.IsActive,
            new Dictionary<string, object>
            {
                ["code"] = x.Code,
                ["internationalName"] = x.InternationalName,
                ["netDays"] = x.NetDays,
                ["endOfMonth"] = x.EndOfMonth,
                ["discountPercent"] = x.DiscountPercent,
                ["discountDays"] = x.DiscountDays,
                ["isDefault"] = x.IsDefault,
                ["isActive"] = x.IsActive
            })).ToList(), page, size, total);
    }
}

public sealed class GetPaymentTermLookupOptionsQueryValidator : AbstractValidator<GetPaymentTermLookupOptionsQuery>
{
    public GetPaymentTermLookupOptionsQueryValidator()
    {
        RuleFor(x => x.PageNumber).GreaterThanOrEqualTo(1);
        RuleFor(x => x.PageSize).InclusiveBetween(1, 200);
    }
}

public sealed class GetPaymentMethodLookupOptionsQueryHandler(MasterDataDbContext dbContext)
    : IRequestHandler<GetPaymentMethodLookupOptionsQuery, PagedResponse<UnifiedOptionItemDto>>
{
    public async ValueTask<PagedResponse<UnifiedOptionItemDto>> Handle(GetPaymentMethodLookupOptionsQuery request, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(request);
        var (page, size) = MasterDataQueryHelpers.NormalizePage(request.PageNumber, request.PageSize);
        var src = dbContext.PaymentMethods.AsNoTracking().AsQueryable();
        if (request.IsActive.HasValue) src = src.Where(x => x.IsActive == request.IsActive.Value);
        if (!string.IsNullOrWhiteSpace(request.Category)) { var cat = PaymentMethodCategory.FromKey(request.Category); src = src.Where(x => x.Category == cat); }
        if (request.RequiresBankAccount.HasValue) src = src.Where(x => x.RequiresBankAccount == request.RequiresBankAccount.Value);
        if (!string.IsNullOrWhiteSpace(request.Keyword))
        {
            string kw = request.Keyword.Trim();
            src = MasterDataQueryHelpers.UseILike(dbContext)
                ? src.Where(x => EF.Functions.ILike(x.Code, $"%{kw}%") || EF.Functions.ILike(x.Name, $"%{kw}%") || EF.Functions.ILike(x.InternationalName, $"%{kw}%"))
                : src.Where(x => x.Code.Contains(kw, StringComparison.OrdinalIgnoreCase) || x.Name.Contains(kw, StringComparison.OrdinalIgnoreCase) || x.InternationalName.Contains(kw, StringComparison.OrdinalIgnoreCase));
        }

        long total = await src.LongCountAsync(cancellationToken).ConfigureAwait(false);
        var ordered = PaymentMethodMappings.SortMap.Apply(src, request.Sort, s => s.OrderBy(x => x.SortOrder).ThenBy(x => x.Code));
        var rows = await ordered.Skip((page - 1) * size).Take(size)
            .Select(x => new
            {
                x.Code,
                x.Name,
                x.InternationalName,
                CategoryKey = x.Category.Key,
                x.RequiresBankAccount,
                x.RequiresReferenceNumber,
                x.SurchargePercent,
                x.IsDefault,
                x.IsActive
            })
            .ToListAsync(cancellationToken)
            .ConfigureAwait(false);

        return MasterDataQueryHelpers.BuildPagedResponse(rows.Select(x => new UnifiedOptionItemDto(
            x.Code, x.Name, x.InternationalName, !x.IsActive,
            new Dictionary<string, object>
            {
                ["code"] = x.Code,
                ["internationalName"] = x.InternationalName,
                ["category"] = x.CategoryKey,
                ["requiresBankAccount"] = x.RequiresBankAccount,
                ["requiresReferenceNumber"] = x.RequiresReferenceNumber,
                ["surchargePercent"] = x.SurchargePercent,
                ["isDefault"] = x.IsDefault,
                ["isActive"] = x.IsActive
            })).ToList(), page, size, total);
    }
}

public sealed class GetPaymentMethodLookupOptionsQueryValidator : AbstractValidator<GetPaymentMethodLookupOptionsQuery>
{
    public GetPaymentMethodLookupOptionsQueryValidator()
    {
        RuleFor(x => x.PageNumber).GreaterThanOrEqualTo(1);
        RuleFor(x => x.PageSize).InclusiveBetween(1, 200);
        RuleFor(x => x.Category).Must(PaymentMethodCategory.IsValidKey!)
            .When(x => !string.IsNullOrWhiteSpace(x.Category));
    }
}

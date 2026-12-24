using FSH.Framework.Core.Exceptions;
using Microsoft.EntityFrameworkCore;
using Villsource.BuzMag.MasterData.Contracts.Dtos.PaymentTerms;
using Villsource.BuzMag.MasterData.Contracts.Services;
using Villsource.BuzMag.MasterData.Data;

namespace Villsource.BuzMag.MasterData.Services;

public sealed class PaymentTermCalculator(MasterDataDbContext dbContext) : IPaymentTermCalculator
{
    public async ValueTask<PaymentTermScheduleDto> CalculateScheduleAsync(
        string paymentTermCode,
        DateOnly documentDate,
        decimal? amount = null,
        CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(paymentTermCode);
        string normalized = paymentTermCode.Trim().ToUpperInvariant();

        var entity = await dbContext.PaymentTerms
            .AsNoTracking()
            .FirstOrDefaultAsync(p => p.Code == normalized, cancellationToken)
            .ConfigureAwait(false)
            ?? throw new NotFoundException($"Payment term '{normalized}' was not found.");

        if (!entity.IsActive)
        {
            throw new InvalidOperationException($"Payment term '{normalized}' is inactive.");
        }

        var (dueDate, discountDueDate) = entity.CalculateDueDates(documentDate);

        decimal? discountAmount = null;
        decimal? earlyPaymentAmount = null;
        if (amount.HasValue && entity.DiscountPercent > 0m)
        {
            discountAmount = Math.Round(amount.Value * (entity.DiscountPercent / 100m), 2, MidpointRounding.AwayFromZero);
            earlyPaymentAmount = amount.Value - discountAmount.Value;
        }

        return new PaymentTermScheduleDto(
            PaymentTermCode: entity.Code,
            DocumentDate: documentDate,
            DueDate: dueDate,
            EarlyDiscountDueDate: discountDueDate,
            DiscountPercent: entity.DiscountPercent,
            OriginalAmount: amount,
            DiscountAmount: discountAmount,
            EarlyPaymentAmount: earlyPaymentAmount);
    }
}

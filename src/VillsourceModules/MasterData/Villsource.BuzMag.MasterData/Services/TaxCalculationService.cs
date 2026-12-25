using FSH.Framework.Core.Exceptions;
using Microsoft.EntityFrameworkCore;
using Villsource.BuzMag.MasterData.Contracts.Dtos.TaxCodes;
using Villsource.BuzMag.MasterData.Contracts.Services;
using Villsource.BuzMag.MasterData.Data;

namespace Villsource.BuzMag.MasterData.Services;

public sealed class TaxCalculationService(MasterDataDbContext dbContext) : ITaxCalculationService
{
    public async ValueTask<TaxCalculationResultDto> CalculateAsync(
        string taxCode,
        decimal amount,
        bool? overrideIsInclusive = null,
        CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(taxCode);
        string normalized = taxCode.Trim().ToUpperInvariant();

        var entity = await dbContext.TaxCodes
            .AsNoTracking()
            .FirstOrDefaultAsync(t => t.Code == normalized, cancellationToken)
            .ConfigureAwait(false)
            ?? throw new NotFoundException($"Tax code '{normalized}' was not found.");

        if (!entity.IsActive)
        {
            throw new InvalidOperationException($"Tax code '{normalized}' is inactive.");
        }

        var (net, tax, gross) = entity.Calculate(amount, overrideIsInclusive);

        return new TaxCalculationResultDto(
            TaxCode: entity.Code,
            TaxType: entity.TaxType.Key,
            Rate: entity.Rate,
            IsInclusive: overrideIsInclusive ?? entity.IsInclusive,
            InputAmount: amount,
            NetAmount: net,
            TaxAmount: tax,
            GrossAmount: gross);
    }
}

using FSH.Framework.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Villsource.BuzMag.MasterData.Data.Seed;

namespace Villsource.BuzMag.MasterData.Data;

public sealed partial class MasterDataDbInitializer(
    MasterDataDbContext dbContext,
    ILogger<MasterDataDbInitializer> logger) : IDbInitializer
{
    public async Task MigrateAsync(CancellationToken cancellationToken)
    {
        if ((await dbContext.Database.GetPendingMigrationsAsync(cancellationToken).ConfigureAwait(false)).Any())
        {
            await dbContext.Database.MigrateAsync(cancellationToken).ConfigureAwait(false);
            LogMigrationsApplied();
        }
    }

    public async Task SeedAsync(CancellationToken cancellationToken)
    {
        var result = await MasterDataDefaultSeeder.SeedAllAsync(dbContext, cancellationToken).ConfigureAwait(false);
        LogSeedCompleted(
            result.CurrenciesAdded,
            result.CountriesAdded,
            result.RegionsAdded,
            result.UnitsOfMeasureAdded,
            result.TaxCodesAdded,
            result.PaymentTermsAdded,
            result.PaymentMethodsAdded,
            result.NumberSequencesAdded);
    }

    [LoggerMessage(Level = LogLevel.Information, Message = "[MasterData] applied migrations")]
    private partial void LogMigrationsApplied();

    [LoggerMessage(
        Level = LogLevel.Information,
        Message = "[MasterData] seeded defaults (currencies={Currencies}, countries={Countries}, regions={Regions}, uoms={Uoms}, taxCodes={TaxCodes}, paymentTerms={PaymentTerms}, paymentMethods={PaymentMethods}, sequences={Sequences})")]
    private partial void LogSeedCompleted(
        int currencies,
        int countries,
        int regions,
        int uoms,
        int taxCodes,
        int paymentTerms,
        int paymentMethods,
        int sequences);
}

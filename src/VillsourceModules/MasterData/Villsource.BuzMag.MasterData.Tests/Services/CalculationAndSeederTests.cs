using Shouldly;
using Villsource.BuzMag.MasterData.Contracts.Constants;
using Villsource.BuzMag.MasterData.Data.Seed;
using Villsource.BuzMag.MasterData.Domain.ExchangeRates;
using Villsource.BuzMag.MasterData.Services;
using Villsource.BuzMag.MasterData.Tests.Support;
using Xunit;

namespace Villsource.BuzMag.MasterData.Tests.Services;

public sealed class CalculationAndSeederTests
{
    [Fact]
    public async Task DefaultSeeder_Should_Be_Idempotent_And_Power_All_Calculations()
    {
        using var db = MasterDataTestDbFactory.Create();

        var first = await MasterDataDefaultSeeder.SeedAllAsync(db, CancellationToken.None);
        first.CurrenciesAdded.ShouldBeGreaterThanOrEqualTo(150);
        first.CountriesAdded.ShouldBeGreaterThanOrEqualTo(249);
        first.RegionsAdded.ShouldBeGreaterThan(3000);
        first.LanguagesAdded.ShouldBeGreaterThanOrEqualTo(180);
        first.TimeZonesAdded.ShouldBeGreaterThanOrEqualTo(350);
        first.UnitsOfMeasureAdded.ShouldBeGreaterThanOrEqualTo(35);
        first.UomConversionsAdded.ShouldBeGreaterThanOrEqualTo(20);
        first.TaxCodesAdded.ShouldBeGreaterThanOrEqualTo(12);
        first.PaymentTermsAdded.ShouldBeGreaterThanOrEqualTo(15);
        first.PaymentMethodsAdded.ShouldBeGreaterThanOrEqualTo(9);
        first.NumberSequencesAdded.ShouldBeGreaterThanOrEqualTo(17);

        // Thai localization enrichment & ISO 3166-2 global coverage sanity checks
        db.Regions.Single(r => r.Code == "TH-10").Name.ShouldBe("กรุงเทพมหานคร");
        db.Regions.Any(r => r.Code == "US-CA").ShouldBeTrue();
        db.Languages.Single(l => l.Code == "TH").Name.ShouldBe("ภาษาไทย");
        db.Languages.Single(l => l.Code == "AR").IsRightToLeft.ShouldBeTrue();

        var bangkok = db.TimeZones.Single(t => t.Code == "Asia/Bangkok");
        bangkok.CountryCode.ShouldBe("TH");
        bangkok.BaseUtcOffsetMinutes.ShouldBe(420);
        bangkok.UtcOffsetLabel.ShouldBe("UTC+07:00");
        bangkok.WindowsId.ShouldBe("SE Asia Standard Time");

        var utc = db.TimeZones.Single(t => t.Code == "UTC");
        utc.BaseUtcOffsetMinutes.ShouldBe(0);
        utc.UtcOffsetLabel.ShouldBe("UTC+00:00");

        var ny = db.TimeZones.Single(t => t.Code == "America/New_York");
        ny.SupportsDaylightSaving.ShouldBeTrue();

        var second = await MasterDataDefaultSeeder.SeedAllAsync(db, CancellationToken.None);
        second.CurrenciesAdded.ShouldBe(0);
        second.CountriesAdded.ShouldBe(0);
        second.RegionsAdded.ShouldBe(0);
        second.LanguagesAdded.ShouldBe(0);
        second.TimeZonesAdded.ShouldBe(0);
        second.UnitsOfMeasureAdded.ShouldBe(0);
        second.UomConversionsAdded.ShouldBe(0);
        second.TaxCodesAdded.ShouldBe(0);
        second.PaymentTermsAdded.ShouldBe(0);
        second.PaymentMethodsAdded.ShouldBe(0);
        second.NumberSequencesAdded.ShouldBe(0);

        // Exchange rate direct & inverse
        var usd = db.Currencies.Single(c => c.Code == "USD");
        var thb = db.Currencies.Single(c => c.Code == "THB");
        db.ExchangeRates.Add(ExchangeRate.Create(usd.Id, thb.Id, ExchangeRateType.Spot, 35.00m, new DateOnly(2026, 12, 1)));
        await db.SaveChangesAsync();

        var fx = new CurrencyExchangeService(db);
        (await fx.ConvertAsync(10m, "USD", "THB", new DateOnly(2026, 12, 25))).ConvertedAmount.ShouldBe(350.00m);
        (await fx.ConvertAsync(350m, "THB", "USD", new DateOnly(2026, 12, 25))).ConvertedAmount.ShouldBe(10.00m);

        // UoM conversion direct, inverse, and 2-hop (TON -> KG -> G)
        var uom = new UomConversionService(db);
        (await uom.ConvertAsync(2m, "DOZ", "PCS")).ConvertedQuantity.ShouldBe(24m);
        (await uom.ConvertAsync(24m, "PCS", "DOZ")).ConvertedQuantity.ShouldBe(2m);
        (await uom.ConvertAsync(1m, "TON", "G")).ConvertedQuantity.ShouldBe(1_000_000m);

        // Tax exclusive, inclusive, and WHT
        var tax = new TaxCalculationService(db);
        var vatEx = await tax.CalculateAsync("VAT7", 1000m);
        vatEx.NetAmount.ShouldBe(1000m);
        vatEx.TaxAmount.ShouldBe(70m);
        vatEx.GrossAmount.ShouldBe(1070m);

        var vatInc = await tax.CalculateAsync("VAT7_INC", 1070m);
        vatInc.NetAmount.ShouldBe(1000m);
        vatInc.TaxAmount.ShouldBe(70m);
        vatInc.GrossAmount.ShouldBe(1070m);

        var wht = await tax.CalculateAsync("WHT3", 1000m);
        wht.TaxAmount.ShouldBe(30m);
        wht.GrossAmount.ShouldBe(970m);

        // Payment term schedule (2/10 Net 30)
        var pt = new PaymentTermCalculator(db);
        var sched = await pt.CalculateScheduleAsync("2_10_NET30", new DateOnly(2026, 12, 1), 1000m);
        sched.DueDate.ShouldBe(new DateOnly(2026, 12, 31));
        sched.EarlyDiscountDueDate.ShouldBe(new DateOnly(2026, 12, 11));
        sched.DiscountAmount.ShouldBe(20m);
        sched.EarlyPaymentAmount.ShouldBe(980m);
    }
}

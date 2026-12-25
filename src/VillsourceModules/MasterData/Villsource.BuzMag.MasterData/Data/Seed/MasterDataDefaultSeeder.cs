using System.Collections.Concurrent;
using FSH.Framework.Persistence;
using Microsoft.EntityFrameworkCore;
using Villsource.BuzMag.MasterData.Contracts.Constants;
using Villsource.BuzMag.MasterData.Contracts.Documents;
using Villsource.BuzMag.MasterData.Contracts.Dtos.NumberSequences;
using Villsource.BuzMag.MasterData.Domain.Currencies;
using Villsource.BuzMag.MasterData.Domain.Geography;
using Villsource.BuzMag.MasterData.Domain.Languages;
using Villsource.BuzMag.MasterData.Domain.NumberSequences;
using Villsource.BuzMag.MasterData.Domain.PaymentMethods;
using Villsource.BuzMag.MasterData.Domain.PaymentTerms;
using Villsource.BuzMag.MasterData.Domain.TaxCodes;
using Villsource.BuzMag.MasterData.Domain.TimeZones;
using Villsource.BuzMag.MasterData.Domain.UnitsOfMeasure;

namespace Villsource.BuzMag.MasterData.Data.Seed;

internal static class MasterDataDefaultSeeder
{
    private static readonly ConcurrentDictionary<string, SemaphoreSlim> TenantSeedLocks = new(StringComparer.OrdinalIgnoreCase);

    internal static async Task<SeedMasterDataResultDto> SeedAllAsync(
        MasterDataDbContext dbContext,
        CancellationToken cancellationToken,
        IDocumentTypeRegistry? documentTypeRegistry = null)
    {
        ArgumentNullException.ThrowIfNull(dbContext);

        string tenantKey = dbContext.TenantInfo?.Id ?? "default";
        var gate = TenantSeedLocks.GetOrAdd(tenantKey, static _ => new SemaphoreSlim(1, 1));

        await gate.WaitAsync(cancellationToken).ConfigureAwait(false);
        try
        {
            if (dbContext.Database.ProviderName?.Contains("Npgsql", StringComparison.OrdinalIgnoreCase) == true)
            {
                var strategy = dbContext.Database.CreateExecutionStrategy();
                return await strategy.ExecuteAsync(async ct =>
                {
                    await using var tx = await dbContext.Database.BeginTransactionAsync(ct).ConfigureAwait(false);
                    // Cross-process / multi-instance PostgreSQL advisory lock scoped to this tenant and transaction.
                    string lockName = $"masterdata_seed_{tenantKey}";
                    await dbContext.Database.ExecuteSqlInterpolatedAsync(
                        $"SELECT pg_advisory_xact_lock(hashtext({lockName}))",
                        ct).ConfigureAwait(false);

                    var result = await ExecuteSeedCoreAsync(dbContext, ct, documentTypeRegistry).ConfigureAwait(false);
                    await tx.CommitAsync(ct).ConfigureAwait(false);
                    return result;
                }, cancellationToken).ConfigureAwait(false);
            }

            return await ExecuteSeedCoreAsync(dbContext, cancellationToken, documentTypeRegistry).ConfigureAwait(false);
        }
        finally
        {
            gate.Release();
        }
    }

    private static async Task<SeedMasterDataResultDto> ExecuteSeedCoreAsync(
        MasterDataDbContext dbContext,
        CancellationToken cancellationToken,
        IDocumentTypeRegistry? documentTypeRegistry = null)
    {
        // Global ISO catalogs (IGlobalEntity — shared once across all tenants)
        int currencies = await SeedCurrenciesAsync(dbContext, cancellationToken).ConfigureAwait(false);
        int countries = await SeedCountriesAsync(dbContext, cancellationToken).ConfigureAwait(false);
        int regions = await SeedRegionsAsync(dbContext, cancellationToken).ConfigureAwait(false);
        int languages = await SeedLanguagesAsync(dbContext, cancellationToken).ConfigureAwait(false);
        int timeZones = await SeedTimeZonesAsync(dbContext, cancellationToken).ConfigureAwait(false);

        // Tenant-scoped operational defaults
        int uoms = await SeedUnitsOfMeasureAsync(dbContext, cancellationToken).ConfigureAwait(false);
        int conversions = await SeedUomConversionsAsync(dbContext, cancellationToken).ConfigureAwait(false);
        int taxCodes = await SeedTaxCodesAsync(dbContext, cancellationToken).ConfigureAwait(false);
        int paymentTerms = await SeedPaymentTermsAsync(dbContext, cancellationToken).ConfigureAwait(false);
        int paymentMethods = await SeedPaymentMethodsAsync(dbContext, cancellationToken).ConfigureAwait(false);
        int sequences = await SeedNumberSequencesAsync(dbContext, cancellationToken, documentTypeRegistry).ConfigureAwait(false);

        return new SeedMasterDataResultDto(
            currencies,
            countries,
            regions,
            languages,
            timeZones,
            uoms,
            conversions,
            taxCodes,
            paymentTerms,
            paymentMethods,
            sequences);
    }

    private static async Task<int> SeedCurrenciesAsync(MasterDataDbContext dbContext, CancellationToken ct)
    {
        var existingCodes = await dbContext.Currencies
            .AsNoTracking()
            .IgnoreQueryFilters([QueryFilters.SoftDelete])
            .Select(x => x.Code)
            .ToHashSetAsync(StringComparer.OrdinalIgnoreCase, ct)
            .ConfigureAwait(false);

        var toAdd = IsoDataCatalog.Currencies
            .Where(seed => !existingCodes.Contains(seed.Code))
            .Select(seed => Currency.Create(
                code: seed.Code,
                name: seed.Name,
                internationalName: seed.InternationalName,
                symbol: seed.Symbol,
                numericCode: seed.NumericCode,
                symbolBeforeAmount: seed.SymbolBeforeAmount,
                decimalPlaces: seed.DecimalPlaces,
                roundingMode: RoundingMode.HalfUp,
                cashRoundingIncrement: seed.CashRoundingIncrement,
                sortOrder: seed.SortOrder,
                isSystemSeeded: true))
            .ToList();

        if (toAdd.Count == 0) return 0;

        await dbContext.Currencies.AddRangeAsync(toAdd, ct).ConfigureAwait(false);
        await dbContext.SaveChangesAsync(ct).ConfigureAwait(false);
        return toAdd.Count;
    }

    private static async Task<int> SeedCountriesAsync(MasterDataDbContext dbContext, CancellationToken ct)
    {
        var existing = await dbContext.Countries
            .AsNoTracking()
            .IgnoreQueryFilters([QueryFilters.SoftDelete])
            .Select(x => x.Alpha2Code)
            .ToHashSetAsync(StringComparer.OrdinalIgnoreCase, ct)
            .ConfigureAwait(false);

        var toAdd = IsoDataCatalog.Countries
            .Where(seed => !existing.Contains(seed.Alpha2Code))
            .Select(seed => Country.Create(
                alpha2Code: seed.Alpha2Code,
                alpha3Code: seed.Alpha3Code,
                name: seed.Name,
                internationalName: seed.InternationalName,
                numericCode: seed.NumericCode,
                phoneDialCode: seed.PhoneDialCode,
                defaultCurrencyCode: seed.DefaultCurrencyCode,
                postalCodeRegex: seed.PostalCodeRegex,
                sortOrder: seed.SortOrder,
                isSystemSeeded: true))
            .ToList();

        if (toAdd.Count == 0) return 0;

        await dbContext.Countries.AddRangeAsync(toAdd, ct).ConfigureAwait(false);
        await dbContext.SaveChangesAsync(ct).ConfigureAwait(false);
        return toAdd.Count;
    }

    private static async Task<int> SeedRegionsAsync(MasterDataDbContext dbContext, CancellationToken ct)
    {
        var countries = await dbContext.Countries
            .AsNoTracking()
            .ToDictionaryAsync(c => c.Alpha2Code, c => c.Id, StringComparer.OrdinalIgnoreCase, ct)
            .ConfigureAwait(false);

        var existingMap = await dbContext.Regions
            .AsNoTracking()
            .IgnoreQueryFilters([QueryFilters.SoftDelete])
            .Select(r => new { r.Id, r.Code, r.CountryId })
            .ToDictionaryAsync(r => r.Code, r => (r.Id, r.CountryId), StringComparer.OrdinalIgnoreCase, ct)
            .ConfigureAwait(false);

        var toAdd = new List<Region>();
        var pendingParents = new List<(Region Region, string ParentCode)>();

        foreach (var seed in IsoDataCatalog.Regions)
        {
            if (!countries.TryGetValue(seed.CountryAlpha2, out var countryId)) continue;
            string code = seed.Code.ToUpperInvariant();
            if (existingMap.ContainsKey(code)) continue;

            var region = Region.Create(
                countryId: countryId,
                code: code,
                name: seed.Name,
                internationalName: seed.InternationalName,
                regionType: seed.RegionType,
                postalCodePrefix: seed.PostalCodePrefix,
                sortOrder: seed.SortOrder,
                isSystemSeeded: true);

            toAdd.Add(region);
            existingMap[code] = (region.Id, countryId);

            if (!string.IsNullOrWhiteSpace(seed.ParentRegionCode))
            {
                pendingParents.Add((region, seed.ParentRegionCode));
            }
        }

        if (toAdd.Count == 0) return 0;

        // Wire parent-child hierarchy within the same country before saving
        foreach (var (region, parentCode) in pendingParents)
        {
            if (existingMap.TryGetValue(parentCode, out var parentInfo)
                && parentInfo.CountryId == region.CountryId
                && parentInfo.Id != region.Id)
            {
                region.Update(
                    region.Name,
                    region.InternationalName,
                    region.RegionType,
                    parentInfo.Id,
                    region.PostalCodePrefix,
                    region.SortOrder);
            }
        }

        await dbContext.Regions.AddRangeAsync(toAdd, ct).ConfigureAwait(false);
        await dbContext.SaveChangesAsync(ct).ConfigureAwait(false);
        return toAdd.Count;
    }

    private static async Task<int> SeedLanguagesAsync(MasterDataDbContext dbContext, CancellationToken ct)
    {
        var existing = await dbContext.Languages
            .AsNoTracking()
            .IgnoreQueryFilters([QueryFilters.SoftDelete])
            .Select(x => x.Code)
            .ToHashSetAsync(StringComparer.OrdinalIgnoreCase, ct)
            .ConfigureAwait(false);

        var toAdd = IsoDataCatalog.Languages
            .Where(seed => !existing.Contains(seed.Code))
            .Select(seed => Language.Create(
                code: seed.Code,
                name: seed.Name,
                internationalName: seed.InternationalName,
                part2BCode: seed.Part2BCode,
                part2TCode: seed.Part2TCode,
                nativeName: seed.NativeName,
                isRightToLeft: seed.IsRightToLeft,
                sortOrder: seed.SortOrder,
                isSystemSeeded: true))
            .ToList();

        if (toAdd.Count == 0) return 0;

        await dbContext.Languages.AddRangeAsync(toAdd, ct).ConfigureAwait(false);
        await dbContext.SaveChangesAsync(ct).ConfigureAwait(false);
        return toAdd.Count;
    }

    private static async Task<int> SeedTimeZonesAsync(MasterDataDbContext dbContext, CancellationToken ct)
    {
        var existing = await dbContext.TimeZones
            .AsNoTracking()
            .IgnoreQueryFilters([QueryFilters.SoftDelete])
            .Select(x => x.Code)
            .ToHashSetAsync(StringComparer.OrdinalIgnoreCase, ct)
            .ConfigureAwait(false);

        var toAdd = IsoDataCatalog.TimeZones
            .Where(seed => !existing.Contains(seed.Code))
            .Select(seed => IsoTimeZone.Create(
                code: seed.Code,
                name: seed.Name,
                internationalName: seed.InternationalName,
                baseUtcOffsetMinutes: seed.BaseUtcOffsetMinutes,
                supportsDaylightSaving: seed.SupportsDaylightSaving,
                windowsId: seed.WindowsId,
                countryCode: seed.CountryCode,
                standardAbbreviation: seed.StandardAbbreviation,
                daylightAbbreviation: seed.DaylightAbbreviation,
                sortOrder: seed.SortOrder,
                isSystemSeeded: true))
            .ToList();

        if (toAdd.Count == 0) return 0;

        await dbContext.TimeZones.AddRangeAsync(toAdd, ct).ConfigureAwait(false);
        await dbContext.SaveChangesAsync(ct).ConfigureAwait(false);
        return toAdd.Count;
    }

    private static async Task<int> SeedUnitsOfMeasureAsync(MasterDataDbContext dbContext, CancellationToken ct)
    {
        var existing = await dbContext.UnitsOfMeasure
            .AsNoTracking()
            .IgnoreQueryFilters([QueryFilters.SoftDelete])
            .Select(x => x.Code)
            .ToHashSetAsync(StringComparer.OrdinalIgnoreCase, ct)
            .ConfigureAwait(false);

        UnitOfMeasure[] defaults =
        [
            UnitOfMeasure.Create("PCS", "ชิ้น", "Piece", "pcs", UomDimension.Count, 0, RoundingMode.HalfUp, true, 1, true),
            UnitOfMeasure.Create("EA", "อัน / หน่วย", "Each", "ea", UomDimension.Count, 0, RoundingMode.HalfUp, false, 2, true),
            UnitOfMeasure.Create("UNIT", "ยูนิต", "Unit", "unit", UomDimension.Count, 0, RoundingMode.HalfUp, false, 3, true),
            UnitOfMeasure.Create("PR", "คู่", "Pair", "pr", UomDimension.Count, 0, RoundingMode.HalfUp, false, 4, true),
            UnitOfMeasure.Create("DOZ", "โหล", "Dozen", "doz", UomDimension.Count, 0, RoundingMode.HalfUp, false, 5, true),
            UnitOfMeasure.Create("PACK", "แพ็ค", "Pack", "pack", UomDimension.Count, 0, RoundingMode.HalfUp, false, 6, true),
            UnitOfMeasure.Create("BOX", "กล่อง", "Box", "box", UomDimension.Count, 0, RoundingMode.HalfUp, false, 7, true),
            UnitOfMeasure.Create("CTN", "ลัง", "Carton", "ctn", UomDimension.Count, 0, RoundingMode.HalfUp, false, 8, true),
            UnitOfMeasure.Create("BAG", "ถุง", "Bag", "bag", UomDimension.Count, 0, RoundingMode.HalfUp, false, 9, true),
            UnitOfMeasure.Create("BTL", "ขวด", "Bottle", "btl", UomDimension.Count, 0, RoundingMode.HalfUp, false, 10, true),
            UnitOfMeasure.Create("ROLL", "ม้วน", "Roll", "roll", UomDimension.Count, 0, RoundingMode.HalfUp, false, 11, true),
            UnitOfMeasure.Create("SET", "ชุด", "Set", "set", UomDimension.Count, 0, RoundingMode.HalfUp, false, 12, true),
            UnitOfMeasure.Create("PAL", "พาเลท", "Pallet", "pal", UomDimension.Count, 0, RoundingMode.HalfUp, false, 13, true),

            UnitOfMeasure.Create("KG", "กิโลกรัม", "Kilogram", "kg", UomDimension.Weight, 3, RoundingMode.HalfUp, true, 20, true),
            UnitOfMeasure.Create("G", "กรัม", "Gram", "g", UomDimension.Weight, 2, RoundingMode.HalfUp, false, 21, true),
            UnitOfMeasure.Create("MG", "มิลลิกรัม", "Milligram", "mg", UomDimension.Weight, 2, RoundingMode.HalfUp, false, 22, true),
            UnitOfMeasure.Create("TON", "ตัน", "Metric Ton", "t", UomDimension.Weight, 3, RoundingMode.HalfUp, false, 23, true),
            UnitOfMeasure.Create("LB", "ปอนด์", "Pound", "lb", UomDimension.Weight, 3, RoundingMode.HalfUp, false, 24, true),
            UnitOfMeasure.Create("OZ", "ออนซ์", "Ounce", "oz", UomDimension.Weight, 2, RoundingMode.HalfUp, false, 25, true),

            UnitOfMeasure.Create("L", "ลิตร", "Liter", "L", UomDimension.Volume, 3, RoundingMode.HalfUp, true, 30, true),
            UnitOfMeasure.Create("ML", "มิลลิลิตร", "Milliliter", "mL", UomDimension.Volume, 2, RoundingMode.HalfUp, false, 31, true),
            UnitOfMeasure.Create("M3", "ลูกบาศก์เมตร", "Cubic Meter", "m³", UomDimension.Volume, 3, RoundingMode.HalfUp, false, 32, true),
            UnitOfMeasure.Create("GAL", "แกลลอน (US)", "US Gallon", "gal", UomDimension.Volume, 3, RoundingMode.HalfUp, false, 33, true),

            UnitOfMeasure.Create("M", "เมตร", "Meter", "m", UomDimension.Length, 2, RoundingMode.HalfUp, true, 40, true),
            UnitOfMeasure.Create("CM", "เซนติเมตร", "Centimeter", "cm", UomDimension.Length, 2, RoundingMode.HalfUp, false, 41, true),
            UnitOfMeasure.Create("MM", "มิลลิเมตร", "Millimeter", "mm", UomDimension.Length, 2, RoundingMode.HalfUp, false, 42, true),
            UnitOfMeasure.Create("KM", "กิโลเมตร", "Kilometer", "km", UomDimension.Length, 3, RoundingMode.HalfUp, false, 43, true),
            UnitOfMeasure.Create("IN", "นิ้ว", "Inch", "in", UomDimension.Length, 2, RoundingMode.HalfUp, false, 44, true),
            UnitOfMeasure.Create("FT", "ฟุต", "Foot", "ft", UomDimension.Length, 2, RoundingMode.HalfUp, false, 45, true),

            UnitOfMeasure.Create("M2", "ตารางเมตร", "Square Meter", "m²", UomDimension.Area, 2, RoundingMode.HalfUp, true, 50, true),
            UnitOfMeasure.Create("FT2", "ตารางฟุต", "Square Foot", "ft²", UomDimension.Area, 2, RoundingMode.HalfUp, false, 51, true),
            UnitOfMeasure.Create("SQW", "ตารางวา", "Square Wa (TH)", "sq.wa", UomDimension.Area, 2, RoundingMode.HalfUp, false, 52, true),
            UnitOfMeasure.Create("RAI", "ไร่", "Rai (TH)", "rai", UomDimension.Area, 2, RoundingMode.HalfUp, false, 53, true),

            UnitOfMeasure.Create("HR", "ชั่วโมง", "Hour", "hr", UomDimension.Time, 2, RoundingMode.HalfUp, true, 60, true),
            UnitOfMeasure.Create("MIN", "นาที", "Minute", "min", UomDimension.Time, 0, RoundingMode.HalfUp, false, 61, true),
            UnitOfMeasure.Create("DAY", "วันทำงาน", "Work Day", "day", UomDimension.Time, 2, RoundingMode.HalfUp, false, 62, true),
            UnitOfMeasure.Create("WEEK", "สัปดาห์", "Week", "wk", UomDimension.Time, 2, RoundingMode.HalfUp, false, 63, true),
            UnitOfMeasure.Create("MONTH", "เดือน", "Month", "mo", UomDimension.Time, 2, RoundingMode.HalfUp, false, 64, true),
            UnitOfMeasure.Create("YEAR", "ปี", "Year", "yr", UomDimension.Time, 2, RoundingMode.HalfUp, false, 65, true),

            UnitOfMeasure.Create("KWH", "กิโลวัตต์-ชั่วโมง", "Kilowatt Hour", "kWh", UomDimension.Energy, 2, RoundingMode.HalfUp, true, 70, true),
            UnitOfMeasure.Create("MWH", "เมกะวัตต์-ชั่วโมง", "Megawatt Hour", "MWh", UomDimension.Energy, 3, RoundingMode.HalfUp, false, 71, true)
        ];

        var toAdd = defaults.Where(u => !existing.Contains(u.Code)).ToList();
        if (toAdd.Count == 0) return 0;

        await dbContext.UnitsOfMeasure.AddRangeAsync(toAdd, ct).ConfigureAwait(false);
        await dbContext.SaveChangesAsync(ct).ConfigureAwait(false);
        return toAdd.Count;
    }

    private static async Task<int> SeedUomConversionsAsync(MasterDataDbContext dbContext, CancellationToken ct)
    {
        var uoms = await dbContext.UnitsOfMeasure
            .AsNoTracking()
            .ToDictionaryAsync(u => u.Code, u => u.Id, StringComparer.OrdinalIgnoreCase, ct)
            .ConfigureAwait(false);

        var existingPairs = await dbContext.UomConversions
            .AsNoTracking()
            .IgnoreQueryFilters([QueryFilters.SoftDelete])
            .Select(c => new { c.FromUomId, c.ToUomId })
            .ToListAsync(ct)
            .ConfigureAwait(false);

        var existingSet = existingPairs.Select(p => (p.FromUomId, p.ToUomId)).ToHashSet();

        (string From, string To, decimal Factor, string Desc)[] pairs =
        [
            ("EA", "PCS", 1m, "1 each = 1 piece"),
            ("PR", "PCS", 2m, "1 pair = 2 pieces"),
            ("DOZ", "PCS", 12m, "1 dozen = 12 pieces"),

            ("KG", "G", 1000m, "1 kilogram = 1,000 grams"),
            ("G", "MG", 1000m, "1 gram = 1,000 milligrams"),
            ("TON", "KG", 1000m, "1 metric ton = 1,000 kilograms"),
            ("LB", "KG", 0.45359237m, "1 pound = 0.45359237 kilograms"),
            ("OZ", "G", 28.34952313m, "1 ounce = 28.34952313 grams"),

            ("L", "ML", 1000m, "1 liter = 1,000 milliliters"),
            ("M3", "L", 1000m, "1 cubic meter = 1,000 liters"),
            ("GAL", "L", 3.78541178m, "1 US gallon = 3.78541178 liters"),

            ("M", "CM", 100m, "1 meter = 100 centimeters"),
            ("CM", "MM", 10m, "1 centimeter = 10 millimeters"),
            ("KM", "M", 1000m, "1 kilometer = 1,000 meters"),
            ("IN", "CM", 2.54m, "1 inch = 2.54 centimeters"),
            ("FT", "M", 0.3048m, "1 foot = 0.3048 meters"),

            ("SQW", "M2", 4m, "1 square wa = 4 square meters"),
            ("RAI", "M2", 1600m, "1 rai = 1,600 square meters"),
            ("M2", "FT2", 10.76391042m, "1 square meter = 10.76391042 square feet"),

            ("HR", "MIN", 60m, "1 hour = 60 minutes"),
            ("DAY", "HR", 8m, "1 standard work day = 8 hours"),
            ("WEEK", "DAY", 5m, "1 standard work week = 5 work days"),
            ("MONTH", "DAY", 22m, "1 standard work month = 22 work days"),
            ("YEAR", "MONTH", 12m, "1 year = 12 months"),

            ("MWH", "KWH", 1000m, "1 megawatt hour = 1,000 kilowatt hours")
        ];

        var toAdd = new List<UnitOfMeasureConversion>();
        foreach (var (from, to, factor, desc) in pairs)
        {
            if (uoms.TryGetValue(from, out var fromId) && uoms.TryGetValue(to, out var toId)
                && !existingSet.Contains((fromId, toId)))
            {
                toAdd.Add(UnitOfMeasureConversion.Create(fromId, toId, factor, true, desc));
            }
        }

        if (toAdd.Count == 0) return 0;

        await dbContext.UomConversions.AddRangeAsync(toAdd, ct).ConfigureAwait(false);
        await dbContext.SaveChangesAsync(ct).ConfigureAwait(false);
        return toAdd.Count;
    }

    private static async Task<int> SeedTaxCodesAsync(MasterDataDbContext dbContext, CancellationToken ct)
    {
        var existing = await dbContext.TaxCodes
            .AsNoTracking()
            .IgnoreQueryFilters([QueryFilters.SoftDelete])
            .Select(x => x.Code)
            .ToHashSetAsync(StringComparer.OrdinalIgnoreCase, ct)
            .ConfigureAwait(false);

        bool hasDefault = await dbContext.TaxCodes.AsNoTracking().AnyAsync(x => x.IsDefault, ct).ConfigureAwait(false);

        TaxCode[] defaults =
        [
            TaxCode.Create("VAT7", "ภาษีมูลค่าเพิ่ม 7% (แยกนอก)", "VAT 7% Exclusive", TaxType.Vat, 7m, false, true, RoundingMode.HalfUp, isDefault: !hasDefault, sortOrder: 1, isSystemSeeded: true),
            TaxCode.Create("VAT7_INC", "ภาษีมูลค่าเพิ่ม 7% (รวมใน)", "VAT 7% Inclusive", TaxType.Vat, 7m, true, true, RoundingMode.HalfUp, sortOrder: 2, isSystemSeeded: true),
            TaxCode.Create("VAT0", "ภาษีมูลค่าเพิ่ม 0% (ส่งออก)", "VAT 0% Zero-Rated", TaxType.Vat, 0m, false, true, RoundingMode.HalfUp, sortOrder: 3, isSystemSeeded: true),
            TaxCode.Create("VAT_EXEMPT", "ยกเว้นภาษีมูลค่าเพิ่ม", "VAT Exempt", TaxType.Exempt, 0m, false, false, RoundingMode.HalfUp, sortOrder: 4, isSystemSeeded: true),
            TaxCode.Create("WHT1", "ภาษีหัก ณ ที่จ่าย 1% (ขนส่ง)", "Withholding Tax 1% (Transport)", TaxType.Withholding, 1m, false, false, RoundingMode.HalfUp, sortOrder: 10, isSystemSeeded: true),
            TaxCode.Create("WHT2", "ภาษีหัก ณ ที่จ่าย 2% (โฆษณา)", "Withholding Tax 2% (Advertising)", TaxType.Withholding, 2m, false, false, RoundingMode.HalfUp, sortOrder: 11, isSystemSeeded: true),
            TaxCode.Create("WHT3", "ภาษีหัก ณ ที่จ่าย 3% (บริการ)", "Withholding Tax 3% (Service)", TaxType.Withholding, 3m, false, false, RoundingMode.HalfUp, sortOrder: 12, isSystemSeeded: true),
            TaxCode.Create("WHT5", "ภาษีหัก ณ ที่จ่าย 5% (ค่าเช่า)", "Withholding Tax 5% (Rent)", TaxType.Withholding, 5m, false, false, RoundingMode.HalfUp, sortOrder: 13, isSystemSeeded: true),
            TaxCode.Create("WHT10", "ภาษีหัก ณ ที่จ่าย 10% (เงินปันผล)", "Withholding Tax 10% (Dividend)", TaxType.Withholding, 10m, false, false, RoundingMode.HalfUp, sortOrder: 14, isSystemSeeded: true),
            TaxCode.Create("WHT15", "ภาษีหัก ณ ที่จ่าย 15% (ต่างประเทศ)", "Withholding Tax 15% (Foreign)", TaxType.Withholding, 15m, false, false, RoundingMode.HalfUp, sortOrder: 15, isSystemSeeded: true),
            TaxCode.Create("SBT3_3", "ภาษีธุรกิจเฉพาะ 3.3%", "Specific Business Tax 3.3%", TaxType.SpecificBusinessTax, 3.3m, false, false, RoundingMode.HalfUp, sortOrder: 20, isSystemSeeded: true),
            TaxCode.Create("GST0", "ภาษีสินค้าและบริการ 0%", "GST 0% Zero-Rated", TaxType.Gst, 0m, false, true, RoundingMode.HalfUp, sortOrder: 30, isSystemSeeded: true)
        ];

        var toAdd = defaults.Where(t => !existing.Contains(t.Code)).ToList();
        if (toAdd.Count == 0) return 0;

        await dbContext.TaxCodes.AddRangeAsync(toAdd, ct).ConfigureAwait(false);
        await dbContext.SaveChangesAsync(ct).ConfigureAwait(false);
        return toAdd.Count;
    }

    private static async Task<int> SeedPaymentTermsAsync(MasterDataDbContext dbContext, CancellationToken ct)
    {
        var existing = await dbContext.PaymentTerms
            .AsNoTracking()
            .IgnoreQueryFilters([QueryFilters.SoftDelete])
            .Select(x => x.Code)
            .ToHashSetAsync(StringComparer.OrdinalIgnoreCase, ct)
            .ConfigureAwait(false);

        bool hasDefault = await dbContext.PaymentTerms.AsNoTracking().AnyAsync(x => x.IsDefault, ct).ConfigureAwait(false);

        PaymentTerm[] defaults =
        [
            PaymentTerm.Create("COD", "เงินสด / ชำระเมื่อส่งมอบ", "Cash on Delivery / Immediate", 0, false, null, 0m, 0, true, false, 1, true),
            PaymentTerm.Create("CIA", "ชำระล่วงหน้า", "Cash in Advance", 0, false, null, 0m, 0, true, false, 2, true),
            PaymentTerm.Create("NET7", "เครดิต 7 วัน", "Net 7 Days", 7, false, null, 0m, 0, false, false, 3, true),
            PaymentTerm.Create("NET10", "เครดิต 10 วัน", "Net 10 Days", 10, false, null, 0m, 0, false, false, 4, true),
            PaymentTerm.Create("NET14", "เครดิต 14 วัน", "Net 14 Days", 14, false, null, 0m, 0, false, false, 5, true),
            PaymentTerm.Create("NET15", "เครดิต 15 วัน", "Net 15 Days", 15, false, null, 0m, 0, false, false, 6, true),
            PaymentTerm.Create("NET30", "เครดิต 30 วัน", "Net 30 Days", 30, false, null, 0m, 0, false, !hasDefault, 7, true),
            PaymentTerm.Create("NET45", "เครดิต 45 วัน", "Net 45 Days", 45, false, null, 0m, 0, false, false, 8, true),
            PaymentTerm.Create("NET60", "เครดิต 60 วัน", "Net 60 Days", 60, false, null, 0m, 0, false, false, 9, true),
            PaymentTerm.Create("NET90", "เครดิต 90 วัน", "Net 90 Days", 90, false, null, 0m, 0, false, false, 10, true),
            PaymentTerm.Create("NET30_EOM", "เครดิต 30 วันหลังสิ้นเดือน", "Net 30 Days End of Month", 30, true, null, 0m, 0, false, false, 11, true),
            PaymentTerm.Create("NET60_EOM", "เครดิต 60 วันหลังสิ้นเดือน", "Net 60 Days End of Month", 60, true, null, 0m, 0, false, false, 12, true),
            PaymentTerm.Create("1_10_NET30", "ส่วนลด 1% ใน 10 วัน เครดิต 30 วัน", "1/10 Net 30", 30, false, null, 1m, 10, false, false, 13, true),
            PaymentTerm.Create("2_10_NET30", "ส่วนลด 2% ใน 10 วัน เครดิต 30 วัน", "2/10 Net 30", 30, false, null, 2m, 10, false, false, 14, true),
            PaymentTerm.Create("2_10_NET60", "ส่วนลด 2% ใน 10 วัน เครดิต 60 วัน", "2/10 Net 60", 60, false, null, 2m, 10, false, false, 15, true)
        ];

        var toAdd = defaults.Where(t => !existing.Contains(t.Code)).ToList();
        if (toAdd.Count == 0) return 0;

        await dbContext.PaymentTerms.AddRangeAsync(toAdd, ct).ConfigureAwait(false);
        await dbContext.SaveChangesAsync(ct).ConfigureAwait(false);
        return toAdd.Count;
    }

    private static async Task<int> SeedPaymentMethodsAsync(MasterDataDbContext dbContext, CancellationToken ct)
    {
        var existing = await dbContext.PaymentMethods
            .AsNoTracking()
            .IgnoreQueryFilters([QueryFilters.SoftDelete])
            .Select(x => x.Code)
            .ToHashSetAsync(StringComparer.OrdinalIgnoreCase, ct)
            .ConfigureAwait(false);

        bool hasDefault = await dbContext.PaymentMethods.AsNoTracking().AnyAsync(x => x.IsDefault, ct).ConfigureAwait(false);

        PaymentMethod[] defaults =
        [
            PaymentMethod.Create("CASH", "เงินสด", "Cash", PaymentMethodCategory.Cash, false, false, false, 0m, false, 1, true),
            PaymentMethod.Create("BANK_TRANSFER", "โอนเงินผ่านธนาคาร", "Bank Transfer", PaymentMethodCategory.BankTransfer, true, true, false, 0m, !hasDefault, 2, true),
            PaymentMethod.Create("PROMPTPAY", "พร้อมเพย์ / QR Code", "PromptPay / QR", PaymentMethodCategory.DigitalWallet, false, true, false, 0m, false, 3, true),
            PaymentMethod.Create("CREDIT_CARD", "บัตรเครดิต", "Credit Card", PaymentMethodCategory.Card, false, true, false, 0m, false, 4, true),
            PaymentMethod.Create("DEBIT_CARD", "บัตรเดบิต", "Debit Card", PaymentMethodCategory.Card, false, true, false, 0m, false, 5, true),
            PaymentMethod.Create("CHEQUE", "เช็คธนาคาร", "Bank Cheque", PaymentMethodCategory.Cheque, true, true, true, 0m, false, 6, true),
            PaymentMethod.Create("E_WALLET", "กระเป๋าเงินอิเล็กทรอนิกส์", "E-Wallet", PaymentMethodCategory.DigitalWallet, false, true, false, 0m, false, 7, true),
            PaymentMethod.Create("CREDIT_NOTE", "หักกลบใบลดหนี้", "Credit Note Offset", PaymentMethodCategory.CreditNote, false, true, false, 0m, false, 8, true),
            PaymentMethod.Create("LETTER_OF_CREDIT", "เลตเตอร์ออฟเครดิต (L/C)", "Letter of Credit (L/C)", PaymentMethodCategory.BankTransfer, true, true, false, 0m, false, 9, true)
        ];

        var toAdd = defaults.Where(m => !existing.Contains(m.Code)).ToList();
        if (toAdd.Count == 0) return 0;

        await dbContext.PaymentMethods.AddRangeAsync(toAdd, ct).ConfigureAwait(false);
        await dbContext.SaveChangesAsync(ct).ConfigureAwait(false);
        return toAdd.Count;
    }

    private static async Task<int> SeedNumberSequencesAsync(MasterDataDbContext dbContext, CancellationToken ct, IDocumentTypeRegistry? documentTypeRegistry = null)
    {
        var existing = await dbContext.NumberSequenceRules
            .AsNoTracking()
            .IgnoreQueryFilters([QueryFilters.SoftDelete])
            .Select(x => x.Code)
            .ToHashSetAsync(StringComparer.OrdinalIgnoreCase, ct)
            .ConfigureAwait(false);

        var existingDocDefaults = await dbContext.NumberSequenceRules
            .AsNoTracking()
            .IgnoreQueryFilters([QueryFilters.SoftDelete])
            .Where(r => r.IsDefaultForDocumentType && r.LegalEntityRefId == null && r.ScopeCode == null)
            .Select(r => r.DocumentTypeCode)
            .ToHashSetAsync(StringComparer.OrdinalIgnoreCase, ct)
            .ConfigureAwait(false);

        List<NumberSequenceRule> defaults =
        [
            NumberSequenceRule.Create("QT_DEFAULT", "ใบเสนอราคา (ค่าเริ่มต้น)", "Quotation (Default)", "QT", "{PREFIX}-{YYYY}{MM}-{SEQ:4}", SequenceResetPolicy.Monthly, prefix: "QT", isDefaultForDocumentType: true, isSystemSeeded: true),
            NumberSequenceRule.Create("SO_DEFAULT", "ใบสั่งขาย (ค่าเริ่มต้น)", "Sales Order (Default)", "SO", "{PREFIX}-{YYYY}{MM}-{SEQ:4}", SequenceResetPolicy.Monthly, prefix: "SO", isDefaultForDocumentType: true, isSystemSeeded: true),
            NumberSequenceRule.Create("DO_DEFAULT", "ใบส่งสินค้า (ค่าเริ่มต้น)", "Delivery Order (Default)", "DO", "{PREFIX}-{YYYY}{MM}-{SEQ:4}", SequenceResetPolicy.Monthly, prefix: "DO", isDefaultForDocumentType: true, isSystemSeeded: true),
            NumberSequenceRule.Create("INV_DEFAULT", "ใบแจ้งหนี้ / ใบกำกับภาษี (ค่าเริ่มต้น)", "Invoice / Tax Invoice (Default)", "INV", "{PREFIX}-{YYYY}{MM}-{SEQ:4}", SequenceResetPolicy.Monthly, prefix: "INV", isDefaultForDocumentType: true, isSystemSeeded: true),
            NumberSequenceRule.Create("CN_DEFAULT", "ใบลดหนี้ (ค่าเริ่มต้น)", "Credit Note (Default)", "CN", "{PREFIX}-{YYYY}{MM}-{SEQ:4}", SequenceResetPolicy.Monthly, prefix: "CN", isDefaultForDocumentType: true, isSystemSeeded: true),
            NumberSequenceRule.Create("DN_DEFAULT", "ใบเพิ่มหนี้ (ค่าเริ่มต้น)", "Debit Note (Default)", "DN", "{PREFIX}-{YYYY}{MM}-{SEQ:4}", SequenceResetPolicy.Monthly, prefix: "DN", isDefaultForDocumentType: true, isSystemSeeded: true),
            NumberSequenceRule.Create("PR_DEFAULT", "ใบขอซื้อ (ค่าเริ่มต้น)", "Purchase Requisition (Default)", "PR", "{PREFIX}-{YYYY}{MM}-{SEQ:4}", SequenceResetPolicy.Monthly, prefix: "PR", isDefaultForDocumentType: true, isSystemSeeded: true),
            NumberSequenceRule.Create("PO_DEFAULT", "ใบสั่งซื้อ (ค่าเริ่มต้น)", "Purchase Order (Default)", "PO", "{PREFIX}-{YYYY}{MM}-{SEQ:4}", SequenceResetPolicy.Monthly, prefix: "PO", isDefaultForDocumentType: true, isSystemSeeded: true),
            NumberSequenceRule.Create("GR_DEFAULT", "ใบรับสินค้า (ค่าเริ่มต้น)", "Goods Receipt (Default)", "GR", "{PREFIX}-{YYYY}{MM}-{SEQ:4}", SequenceResetPolicy.Monthly, prefix: "GR", isDefaultForDocumentType: true, isSystemSeeded: true),
            NumberSequenceRule.Create("BILL_DEFAULT", "ใบวางบิลผู้ขาย (ค่าเริ่มต้น)", "Vendor Bill (Default)", "BILL", "{PREFIX}-{YYYY}{MM}-{SEQ:4}", SequenceResetPolicy.Monthly, prefix: "BILL", isDefaultForDocumentType: true, isSystemSeeded: true),
            NumberSequenceRule.Create("PV_DEFAULT", "ใบสำคัญจ่าย (ค่าเริ่มต้น)", "Payment Voucher (Default)", "PV", "{PREFIX}-{YYYY}{MM}-{SEQ:4}", SequenceResetPolicy.Monthly, prefix: "PV", isDefaultForDocumentType: true, isSystemSeeded: true),
            NumberSequenceRule.Create("RV_DEFAULT", "ใบสำคัญรับ (ค่าเริ่มต้น)", "Receipt Voucher (Default)", "RV", "{PREFIX}-{YYYY}{MM}-{SEQ:4}", SequenceResetPolicy.Monthly, prefix: "RV", isDefaultForDocumentType: true, isSystemSeeded: true),
            NumberSequenceRule.Create("JV_DEFAULT", "สมุดรายวันทั่วไป (ค่าเริ่มต้น)", "Journal Voucher (Default)", "JV", "{PREFIX}-{YYYY}{MM}-{SEQ:4}", SequenceResetPolicy.Monthly, prefix: "JV", isDefaultForDocumentType: true, isSystemSeeded: true),

            NumberSequenceRule.Create("PA_DEFAULT", "คำสั่งเปลี่ยนแปลงบุคลากร (ค่าเริ่มต้น)", "Personnel Action (Default)", "PA", "{PREFIX}-{YYYY}{MM}-{SEQ:4}", SequenceResetPolicy.Monthly, prefix: "PA", isDefaultForDocumentType: true, isSystemSeeded: true),
            NumberSequenceRule.Create("TRF_DEFAULT", "คำสั่งโอนย้ายตำแหน่ง (ค่าเริ่มต้น)", "Position Transfer (Default)", "TRF", "{PREFIX}-{YYYY}{MM}-{SEQ:4}", SequenceResetPolicy.Monthly, prefix: "TRF", isDefaultForDocumentType: true, isSystemSeeded: true),
            NumberSequenceRule.Create("PRM_DEFAULT", "คำสั่งเลื่อนตำแหน่ง (ค่าเริ่มต้น)", "Worker Promotion (Default)", "PRM", "{PREFIX}-{YYYY}{MM}-{SEQ:4}", SequenceResetPolicy.Monthly, prefix: "PRM", isDefaultForDocumentType: true, isSystemSeeded: true),
            NumberSequenceRule.Create("TRM_DEFAULT", "คำสั่งสิ้นสุดการจ้าง (ค่าเริ่มต้น)", "Worker Termination (Default)", "TRM", "{PREFIX}-{YYYY}{MM}-{SEQ:4}", SequenceResetPolicy.Monthly, prefix: "TRM", isDefaultForDocumentType: true, isSystemSeeded: true)
        ];

        var builtInDocTypes = defaults.Select(d => d.DocumentTypeCode).ToHashSet(StringComparer.OrdinalIgnoreCase);
        foreach (var docType in documentTypeRegistry?.All ?? [])
        {
            if (builtInDocTypes.Contains(docType.Code) || existingDocDefaults.Contains(docType.Code))
            {
                continue;
            }

            string ruleCode = $"{docType.Code}_DEFAULT";
            if (!existing.Contains(ruleCode))
            {
                defaults.Add(NumberSequenceRule.Create(
                    code: ruleCode,
                    name: $"{docType.Name} (ค่าเริ่มต้น)",
                    internationalName: $"{docType.Name} (Default)",
                    documentTypeCode: docType.Code,
                    formatTemplate: "{PREFIX}-{YYYY}{MM}-{SEQ:4}",
                    resetPolicy: SequenceResetPolicy.Monthly,
                    prefix: docType.Code,
                    isDefaultForDocumentType: true,
                    isSystemSeeded: true));
            }
        }

        var toAdd = defaults.Where(r => !existing.Contains(r.Code)).ToList();
        if (toAdd.Count == 0) return 0;

        await dbContext.NumberSequenceRules.AddRangeAsync(toAdd, ct).ConfigureAwait(false);
        await dbContext.SaveChangesAsync(ct).ConfigureAwait(false);
        return toAdd.Count;
    }
}

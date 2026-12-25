using System.Globalization;
using System.Reflection;
using DataStandardizer.Geography;
using DataStandardizer.Language;
using DataStandardizer.Money;
using TimeZoneConverter;
using TimeZoneNames;
using Villsource.BuzMag.MasterData.Contracts.Constants;

namespace Villsource.BuzMag.MasterData.Data.Seed;

internal sealed record GlobalRegionSeed(
    string CountryAlpha2,
    string Code,
    string? ParentRegionCode,
    string Name,
    string InternationalName,
    RegionType RegionType,
    string? PostalCodePrefix,
    int SortOrder);

internal sealed record GlobalLanguageSeed(
    string Code,
    string? Part2BCode,
    string? Part2TCode,
    string Name,
    string InternationalName,
    string? NativeName,
    bool IsRightToLeft,
    int SortOrder);

internal sealed record GlobalTimeZoneSeed(
    string Code,
    string? WindowsId,
    string? CountryCode,
    string Name,
    string InternationalName,
    string? StandardAbbreviation,
    string? DaylightAbbreviation,
    int BaseUtcOffsetMinutes,
    bool SupportsDaylightSaving,
    int SortOrder);

/// <summary>
/// Builds complete global ISO catalogs from DataStandardizer (ISO 3166-1, ISO 3166-2, ISO 4217, ISO 639-1)
/// enriched with existing Thai/phone/currency/postal metadata.
/// </summary>
internal static class IsoDataCatalog
{
    private static readonly Lazy<IReadOnlyList<IsoCurrencySeed>> CurrenciesLazy = new(BuildCurrencies);
    private static readonly Lazy<IReadOnlyList<IsoCountrySeed>> CountriesLazy = new(BuildCountries);
    private static readonly Lazy<IReadOnlyList<GlobalRegionSeed>> RegionsLazy = new(BuildRegions);
    private static readonly Lazy<IReadOnlyList<GlobalLanguageSeed>> LanguagesLazy = new(BuildLanguages);
    private static readonly Lazy<IReadOnlyList<GlobalTimeZoneSeed>> TimeZonesLazy = new(BuildTimeZones);

    internal static IReadOnlyList<IsoCurrencySeed> Currencies => CurrenciesLazy.Value;
    internal static IReadOnlyList<IsoCountrySeed> Countries => CountriesLazy.Value;
    internal static IReadOnlyList<GlobalRegionSeed> Regions => RegionsLazy.Value;
    internal static IReadOnlyList<GlobalLanguageSeed> Languages => LanguagesLazy.Value;
    internal static IReadOnlyList<GlobalTimeZoneSeed> TimeZones => TimeZonesLazy.Value;

    private static List<IsoCurrencySeed> BuildCurrencies()
    {
        var enrichMap = IsoCurrencyCatalog.All.ToDictionary(c => c.Code, StringComparer.OrdinalIgnoreCase);
        var result = new Dictionary<string, IsoCurrencySeed>(StringComparer.OrdinalIgnoreCase);

        int fallbackSort = 200;
        foreach (Iso4217CurrencyCurrent value in Enum.GetValues<Iso4217CurrencyCurrent>())
        {
            string code = value.ToString().ToUpperInvariant();
            if (code.Length != 3) continue;

            var field = typeof(Iso4217CurrencyCurrent).GetField(value.ToString());
            var attr = field?.GetCustomAttribute<Iso4217CurrencyCodeAttribute>();
            if (attr is null || attr.IsFundsCode) continue;

            if (enrichMap.TryGetValue(code, out var enriched))
            {
                result[code] = enriched;
            }
            else
            {
                int minorUnits = attr.MinorUnits is >= 0 and <= 6 ? attr.MinorUnits.Value : 2;
                decimal increment = minorUnits == 0 ? 1m : (decimal)Math.Pow(10, -minorUnits);
                string intlName = string.IsNullOrWhiteSpace(attr.CurrencyName) ? attr.EnglishName ?? code : attr.CurrencyName;
                string numeric = ((int)value).ToString("D3", CultureInfo.InvariantCulture);

                result[code] = new IsoCurrencySeed(
                    Code: code,
                    NumericCode: numeric,
                    Name: intlName,
                    InternationalName: intlName,
                    Symbol: code,
                    SymbolBeforeAmount: true,
                    DecimalPlaces: minorUnits,
                    CashRoundingIncrement: increment,
                    SortOrder: fallbackSort++);
            }
        }

        // Preserve any extra entries from IsoCurrencyCatalog not already added
        foreach (var existing in IsoCurrencyCatalog.All)
        {
            result.TryAdd(existing.Code, existing);
        }

        return result.Values
            .OrderBy(c => c.SortOrder)
            .ThenBy(c => c.Code, StringComparer.Ordinal)
            .ToList();
    }

    private static List<IsoCountrySeed> BuildCountries()
    {
        var enrichMap = IsoCountryCatalog.All.ToDictionary(c => c.Alpha2Code, StringComparer.OrdinalIgnoreCase);
        var result = new Dictionary<string, IsoCountrySeed>(StringComparer.OrdinalIgnoreCase);

        int fallbackSort = 300;
        foreach (Iso3166Part1Alpha2Country value in Enum.GetValues<Iso3166Part1Alpha2Country>())
        {
            string alpha2 = value.ToString().ToUpperInvariant();
            if (alpha2.Length != 2) continue;

            if (enrichMap.TryGetValue(alpha2, out var enriched))
            {
                result[alpha2] = enriched;
                continue;
            }

            var field = typeof(Iso3166Part1Alpha2Country).GetField(value.ToString());
            var attr = field?.GetCustomAttribute<Iso3166CountryCodeAttribute>();
            string alpha3 = alpha2 + "X";
            if (Enum.IsDefined((Iso3166Part1Alpha3Country)(ushort)value))
            {
                alpha3 = ((Iso3166Part1Alpha3Country)(ushort)value).ToString().ToUpperInvariant();
            }

            string numeric = ((ushort)value).ToString("D3", CultureInfo.InvariantCulture);
            string intlName = attr?.EnglishShortName ?? attr?.EnglishName ?? alpha2;

            result[alpha2] = new IsoCountrySeed(
                Alpha2Code: alpha2,
                Alpha3Code: alpha3.Length == 3 ? alpha3 : alpha2 + "X",
                NumericCode: numeric,
                Name: intlName,
                InternationalName: intlName,
                PhoneDialCode: null,
                DefaultCurrencyCode: null,
                PostalCodeRegex: null,
                SortOrder: fallbackSort++);
        }

        foreach (var existing in IsoCountryCatalog.All)
        {
            result.TryAdd(existing.Alpha2Code, existing);
        }

        return result.Values
            .OrderBy(c => c.SortOrder)
            .ThenBy(c => c.Alpha2Code, StringComparer.Ordinal)
            .ToList();
    }

    private static List<GlobalRegionSeed> BuildRegions()
    {
        var thaiEnrich = IsoThaiRegionCatalog.All.ToDictionary(r => r.Code, StringComparer.OrdinalIgnoreCase);
        var result = new Dictionary<string, GlobalRegionSeed>(StringComparer.OrdinalIgnoreCase);
        var countrySet = new HashSet<string>(Countries.Select(c => c.Alpha2Code), StringComparer.OrdinalIgnoreCase);

        var rootType = typeof(Iso3166Part2Subdivision);
        var nestedCountries = rootType.GetNestedTypes(BindingFlags.Public | BindingFlags.Static);

        foreach (var countryContainer in nestedCountries.OrderBy(t => t.Name, StringComparer.Ordinal))
        {
            string alpha2 = countryContainer.Name.ToUpperInvariant();
            if (alpha2.Length != 2 || !countrySet.Contains(alpha2)) continue;

            // Build category id -> English category name lookup for this country
            var categoryMap = new Dictionary<ushort, string>();
            foreach (var catAttr in countryContainer.GetCustomAttributes<Iso3166SubdivisionCategoryNameAttribute>()
                .Where(c => !string.IsNullOrWhiteSpace(c.CategoryName)
                    && (string.Equals(c.Iso639Part1Code, "en", StringComparison.OrdinalIgnoreCase)
                        || !categoryMap.ContainsKey(c.CategoryIdentifier))))
            {
                categoryMap[catAttr.CategoryIdentifier] = catAttr.CategoryName;
            }

            var fields = countryContainer.GetFields(BindingFlags.Public | BindingFlags.Static)
                .Where(f => f.FieldType == typeof(Iso3166Part2Subdivision));

            int sortIndex = 1;
            foreach (var field in fields)
            {
                var codeAttr = field.GetCustomAttribute<Iso3166SubdivisionCodeAttribute>();
                if (codeAttr is null || string.IsNullOrWhiteSpace(codeAttr.SubdivisionCode)) continue;

                string code = codeAttr.SubdivisionCode.Trim().ToUpperInvariant();
                if (code.Length > 30) continue;

                string? parentCode = string.IsNullOrWhiteSpace(codeAttr.SubdivisionParentCode)
                    ? null
                    : codeAttr.SubdivisionParentCode.Trim().ToUpperInvariant();

                if (string.Equals(parentCode, code, StringComparison.OrdinalIgnoreCase))
                {
                    parentCode = null;
                }

                if (thaiEnrich.TryGetValue(code, out var th))
                {
                    result[code] = new GlobalRegionSeed(
                        CountryAlpha2: alpha2,
                        Code: code,
                        ParentRegionCode: parentCode,
                        Name: th.Name,
                        InternationalName: th.InternationalName,
                        RegionType: th.RegionType,
                        PostalCodePrefix: th.PostalCodePrefix,
                        SortOrder: th.SortOrder);
                    continue;
                }

                string? intlName = codeAttr.EnglishName;
                if (string.IsNullOrWhiteSpace(intlName))
                {
                    var nameAttrs = field.GetCustomAttributes<Iso3166SubdivisionNameAttribute>().ToList();
                    intlName = nameAttrs.FirstOrDefault(n => string.Equals(n.Iso639Part1Code, "en", StringComparison.OrdinalIgnoreCase))?.SubdivisionName
                        ?? nameAttrs.FirstOrDefault()?.SubdivisionName
                        ?? codeAttr.FrenchName
                        ?? code;
                }

                string? categoryName = categoryMap.GetValueOrDefault(codeAttr.SubdivisionCategoryIdentifier);
                var regionType = MapCategoryToRegionType(categoryName);

                result[code] = new GlobalRegionSeed(
                    CountryAlpha2: alpha2,
                    Code: code,
                    ParentRegionCode: parentCode,
                    Name: intlName.Trim(),
                    InternationalName: intlName.Trim(),
                    RegionType: regionType,
                    PostalCodePrefix: null,
                    SortOrder: sortIndex++);
            }
        }

        // Ensure all curated Thai entries exist even if a code differs
        foreach (var th in IsoThaiRegionCatalog.All)
        {
            result.TryAdd(th.Code, new GlobalRegionSeed(
                th.CountryAlpha2, th.Code, null, th.Name, th.InternationalName, th.RegionType, th.PostalCodePrefix, th.SortOrder));
        }

        return result.Values
            .OrderBy(r => r.CountryAlpha2, StringComparer.Ordinal)
            .ThenBy(r => r.SortOrder)
            .ThenBy(r => r.Code, StringComparer.Ordinal)
            .ToList();
    }

    private static List<GlobalLanguageSeed> BuildLanguages()
    {
        var preferredSort = new Dictionary<string, (int Order, string? ThaiName)>(StringComparer.OrdinalIgnoreCase)
        {
            ["th"] = (1, "ภาษาไทย"),
            ["en"] = (2, "ภาษาอังกฤษ"),
            ["zh"] = (3, "ภาษาจีน"),
            ["ja"] = (4, "ภาษาญี่ปุ่น"),
            ["ko"] = (5, "ภาษาเกาหลี"),
            ["vi"] = (6, "ภาษาเวียดนาม"),
            ["ms"] = (7, "ภาษามาเลย์"),
            ["id"] = (8, "ภาษาอินโดนีเซีย"),
            ["lo"] = (9, "ภาษาลาว"),
            ["my"] = (10, "ภาษาเมียนมา"),
            ["km"] = (11, "ภาษาเขมร"),
            ["fr"] = (12, "ภาษาฝรั่งเศส"),
            ["de"] = (13, "ภาษาเยอรมัน"),
            ["es"] = (14, "ภาษาสเปน"),
            ["ar"] = (15, "ภาษาอาหรับ"),
            ["ru"] = (16, "ภาษารัสเซีย")
        };

        var result = new Dictionary<string, GlobalLanguageSeed>(StringComparer.OrdinalIgnoreCase);
        var fields = typeof(Iso639Part1Language).GetFields(BindingFlags.Public | BindingFlags.Static)
            .Where(f => f.FieldType == typeof(Iso639Part1Language));

        int fallbackSort = 100;
        foreach (var field in fields)
        {
            var attr = field.GetCustomAttribute<Iso639LanguageCodeAttribute>();
            if (attr is null) continue;

            string rawCode = !string.IsNullOrWhiteSpace(attr.Part1Code) ? attr.Part1Code : field.Name;
            string code = Domain.Languages.Language.NormalizeIsoCode(rawCode);
            if (code.Length != 2) continue;

            string intlName = attr.EnglishName?.Trim() ?? string.Empty;
            if (intlName.Length == 0)
            {
                intlName = string.IsNullOrWhiteSpace(attr.PrintName) ? code : attr.PrintName.Trim();
            }

            string? nativeName = null;
            bool isRtl = false;
            try
            {
                var culture = CultureInfo.GetCultureInfo(code);
                if (!string.IsNullOrWhiteSpace(culture.NativeName))
                {
                    nativeName = culture.NativeName;
                }

                isRtl = culture.TextInfo.IsRightToLeft;
            }
            catch (CultureNotFoundException)
            {
                // Ignore ISO 639-1 codes not present in OS ICU tables
            }

            int sortOrder = fallbackSort++;
            string displayName = intlName;
            if (preferredSort.TryGetValue(code, out var pref))
            {
                sortOrder = pref.Order;
                if (!string.IsNullOrWhiteSpace(pref.ThaiName))
                {
                    displayName = pref.ThaiName;
                }
            }

            result[code] = new GlobalLanguageSeed(
                Code: code,
                Part2BCode: attr.Part2BCode,
                Part2TCode: attr.Part2TCode,
                Name: displayName,
                InternationalName: intlName,
                NativeName: nativeName,
                IsRightToLeft: isRtl,
                SortOrder: sortOrder);
        }

        return result.Values
            .OrderBy(l => l.SortOrder)
            .ThenBy(l => l.Code, StringComparer.Ordinal)
            .ToList();
    }

    private static List<GlobalTimeZoneSeed> BuildTimeZones()
    {
        var preferredSort = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase)
        {
            ["Asia/Bangkok"] = 1,
            ["UTC"] = 2,
            ["Asia/Singapore"] = 3,
            ["Asia/Kuala_Lumpur"] = 4,
            ["Asia/Jakarta"] = 5,
            ["Asia/Ho_Chi_Minh"] = 6,
            ["Asia/Manila"] = 7,
            ["Asia/Vientiane"] = 8,
            ["Asia/Phnom_Penh"] = 9,
            ["Asia/Yangon"] = 10,
            ["Asia/Tokyo"] = 11,
            ["Asia/Seoul"] = 12,
            ["Asia/Shanghai"] = 13,
            ["Asia/Hong_Kong"] = 14,
            ["Asia/Taipei"] = 15,
            ["Asia/Kolkata"] = 16,
            ["Asia/Dubai"] = 17,
            ["Europe/London"] = 18,
            ["Europe/Paris"] = 19,
            ["Europe/Berlin"] = 20,
            ["America/New_York"] = 21,
            ["America/Chicago"] = 22,
            ["America/Denver"] = 23,
            ["America/Los_Angeles"] = 24,
            ["Australia/Sydney"] = 25
        };

        var countryByZone = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        foreach (string alpha2 in Countries.Select(country => country.Alpha2Code))
        {
            var countryZones = TZNames.GetTimeZonesForCountry(alpha2, "en");
            if (countryZones is null) continue;

            foreach (string ianaId in countryZones.Keys.Where(k => !string.IsNullOrWhiteSpace(k)))
            {
                countryByZone.TryAdd(ianaId.Trim(), alpha2);
            }
        }

        // Canonical IANA zones associated with ISO 3166-1 countries + explicit UTC
        var candidateIds = new HashSet<string>(countryByZone.Keys, StringComparer.OrdinalIgnoreCase)
        {
            "UTC"
        };

        var result = new Dictionary<string, GlobalTimeZoneSeed>(StringComparer.OrdinalIgnoreCase);
        foreach (string id in candidateIds)
        {
            if (id.Length > 64) continue;
            if (!TZConvert.TryGetTimeZoneInfo(id, out var tzInfo) || tzInfo is null) continue;

            // We store the Windows time zone ID string itself for cross-platform interoperability metadata.
#pragma warning disable S6575
            string? windowsId = TZConvert.TryIanaToWindows(id, out string? winId) ? winId : null;
#pragma warning restore S6575
            string? countryCode = countryByZone.GetValueOrDefault(id);

            TimeZoneValues? enNames = TryGet(() => TZNames.GetNamesForTimeZone(id, "en"));
            TimeZoneValues? thNames = TryGet(() => TZNames.GetNamesForTimeZone(id, "th"));
            TimeZoneValues? enAbbr = TryGet(() => TZNames.GetAbbreviationsForTimeZone(id, "en"));

            string intlName = FirstNonEmpty(enNames?.Generic, enNames?.Standard, id);
            string localName = FirstNonEmpty(thNames?.Generic, thNames?.Standard, intlName);
            string? stdAbbr = NormalizeAbbr(enAbbr?.Standard ?? enAbbr?.Generic);
            string? dstAbbr = tzInfo.SupportsDaylightSavingTime ? NormalizeAbbr(enAbbr?.Daylight) : null;

            int offsetMinutes = (int)Math.Round(tzInfo.BaseUtcOffset.TotalMinutes);
            if (offsetMinutes is < -720 or > 840) continue;

            int sortOrder = preferredSort.GetValueOrDefault(id, 1000);

            result[id] = new GlobalTimeZoneSeed(
                Code: id,
                WindowsId: windowsId,
                CountryCode: countryCode,
                Name: localName,
                InternationalName: intlName,
                StandardAbbreviation: stdAbbr,
                DaylightAbbreviation: dstAbbr,
                BaseUtcOffsetMinutes: offsetMinutes,
                SupportsDaylightSaving: tzInfo.SupportsDaylightSavingTime,
                SortOrder: sortOrder);
        }

        return result.Values
            .OrderBy(t => t.SortOrder)
            .ThenBy(t => t.BaseUtcOffsetMinutes)
            .ThenBy(t => t.Code, StringComparer.Ordinal)
            .ToList();
    }

    private static TimeZoneValues? TryGet(Func<TimeZoneValues> getter)
    {
        try
        {
            return getter();
        }
        catch (ArgumentException)
        {
            return null;
        }
    }

    private static string FirstNonEmpty(params string?[] candidates) =>
        candidates.FirstOrDefault(c => !string.IsNullOrWhiteSpace(c))?.Trim() ?? string.Empty;

    private static string? NormalizeAbbr(string? value)
    {
        if (string.IsNullOrWhiteSpace(value)) return null;
        string trimmed = value.Trim();
        return trimmed.Length <= 16 ? trimmed : trimmed[..16];
    }

    private static RegionType MapCategoryToRegionType(string? categoryName)
    {
        if (string.IsNullOrWhiteSpace(categoryName)) return RegionType.Province;
        string upper = categoryName.ToUpperInvariant();

        if (upper.Contains("STATE", StringComparison.Ordinal)) return RegionType.State;
        if (upper.Contains("MUNICIPALITY", StringComparison.Ordinal)
            || upper.Contains("CITY", StringComparison.Ordinal)
            || upper.Contains("METROPOLITAN", StringComparison.Ordinal)
            || upper.Contains("TOWN", StringComparison.Ordinal)
            || upper.Contains("COMMUNE", StringComparison.Ordinal))
        {
            return RegionType.Municipality;
        }

        if (upper.Contains("DISTRICT", StringComparison.Ordinal)
            || upper.Contains("COUNTY", StringComparison.Ordinal)
            || upper.Contains("BOROUGH", StringComparison.Ordinal)
            || upper.Contains("CANTON", StringComparison.Ordinal)
            || upper.Contains("PARISH", StringComparison.Ordinal)
            || upper.Contains("WARD", StringComparison.Ordinal))
        {
            return RegionType.District;
        }

        if (upper.Contains("SUBDISTRICT", StringComparison.Ordinal)
            || upper.Contains("SUB-DISTRICT", StringComparison.Ordinal))
        {
            return RegionType.SubDistrict;
        }

        return RegionType.Province;
    }
}

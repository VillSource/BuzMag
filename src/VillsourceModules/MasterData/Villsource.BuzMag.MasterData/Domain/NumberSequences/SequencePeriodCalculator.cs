using System.Globalization;
using Villsource.BuzMag.MasterData.Contracts.Constants;

namespace Villsource.BuzMag.MasterData.Domain.NumberSequences;

internal static class SequencePeriodCalculator
{
    internal static bool IsValidTimeZone(string? timeZoneId) =>
        !string.IsNullOrWhiteSpace(timeZoneId) && TimeZoneInfo.TryFindSystemTimeZoneById(timeZoneId.Trim(), out _);

    internal static TimeZoneInfo ResolveTimeZone(string timeZoneId)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(timeZoneId);
        return TimeZoneInfo.FindSystemTimeZoneById(timeZoneId.Trim());
    }

    internal static DateOnly ToLocalDate(DateTimeOffset utcOrOffsetTimestamp, string timeZoneId)
    {
        var tz = ResolveTimeZone(timeZoneId);
        var local = TimeZoneInfo.ConvertTime(utcOrOffsetTimestamp, tz);
        return DateOnly.FromDateTime(local.DateTime);
    }

    internal static int GetFiscalYear(DateOnly localDate, int fiscalYearStartMonth)
    {
        if (fiscalYearStartMonth == 1)
        {
            return localDate.Year;
        }

        return localDate.Month >= fiscalYearStartMonth
            ? localDate.Year + 1
            : localDate.Year;
    }

    internal static int GetFiscalMonthIndex(DateOnly localDate, int fiscalYearStartMonth)
    {
        return ((localDate.Month - fiscalYearStartMonth + 12) % 12) + 1;
    }

    internal static string ComputePeriodBucketKey(
        SequenceResetPolicy resetPolicy,
        DateOnly localDate,
        int fiscalYearStartMonth,
        bool useFiscalCalendarForSubPeriods,
        int resetDayOfWeek)
    {
        ArgumentNullException.ThrowIfNull(resetPolicy);

        if (resetPolicy == SequenceResetPolicy.Never)
        {
            return "GLOBAL";
        }

        if (resetPolicy == SequenceResetPolicy.Yearly)
        {
            return string.Create(CultureInfo.InvariantCulture, $"Y:{localDate.Year:0000}");
        }

        if (resetPolicy == SequenceResetPolicy.FiscalYearly)
        {
            int fy = GetFiscalYear(localDate, fiscalYearStartMonth);
            return string.Create(CultureInfo.InvariantCulture, $"FY:{fy:0000}");
        }

        if (resetPolicy == SequenceResetPolicy.HalfYearly)
        {
            if (useFiscalCalendarForSubPeriods && fiscalYearStartMonth != 1)
            {
                int fy = GetFiscalYear(localDate, fiscalYearStartMonth);
                int fh = GetFiscalMonthIndex(localDate, fiscalYearStartMonth) <= 6 ? 1 : 2;
                return string.Create(CultureInfo.InvariantCulture, $"FHY:{fy:0000}-H{fh}");
            }

            int half = localDate.Month <= 6 ? 1 : 2;
            return string.Create(CultureInfo.InvariantCulture, $"HY:{localDate.Year:0000}-H{half}");
        }

        if (resetPolicy == SequenceResetPolicy.Quarterly)
        {
            if (useFiscalCalendarForSubPeriods && fiscalYearStartMonth != 1)
            {
                int fy = GetFiscalYear(localDate, fiscalYearStartMonth);
                int fq = ((GetFiscalMonthIndex(localDate, fiscalYearStartMonth) - 1) / 3) + 1;
                return string.Create(CultureInfo.InvariantCulture, $"FQ:{fy:0000}-Q{fq}");
            }

            int quarter = ((localDate.Month - 1) / 3) + 1;
            return string.Create(CultureInfo.InvariantCulture, $"Q:{localDate.Year:0000}-Q{quarter}");
        }

        if (resetPolicy == SequenceResetPolicy.Monthly)
        {
            return string.Create(CultureInfo.InvariantCulture, $"M:{localDate.Year:0000}-{localDate.Month:00}");
        }

        if (resetPolicy == SequenceResetPolicy.Weekly)
        {
            var startDay = (DayOfWeek)resetDayOfWeek;
            if (startDay == DayOfWeek.Monday)
            {
                var dt = localDate.ToDateTime(TimeOnly.MinValue);
                int isoYear = ISOWeek.GetYear(dt);
                int isoWeek = ISOWeek.GetWeekOfYear(dt);
                return string.Create(CultureInfo.InvariantCulture, $"W:{isoYear:0000}-W{isoWeek:00}");
            }

            int diff = (7 + (localDate.DayOfWeek - startDay)) % 7;
            var weekStart = localDate.AddDays(-diff);
            return string.Create(CultureInfo.InvariantCulture, $"CW:{weekStart.Year:0000}-{weekStart.Month:00}-{weekStart.Day:00}");
        }

        if (resetPolicy == SequenceResetPolicy.Daily)
        {
            return string.Create(CultureInfo.InvariantCulture, $"D:{localDate.Year:0000}-{localDate.Month:00}-{localDate.Day:00}");
        }

        throw new InvalidOperationException($"Unsupported reset policy '{resetPolicy.Key}'.");
    }

    internal static string ComputeScopeBucketKey(
        bool separateCounterPerScope,
        string? legalEntityRefId,
        string? legalEntityCode,
        string? scopeCode)
    {
        if (!separateCounterPerScope)
        {
            return "DEFAULT";
        }

        string? lePart = null;
        if (!string.IsNullOrWhiteSpace(legalEntityCode))
        {
            lePart = legalEntityCode.Trim().ToUpperInvariant();
        }
        else if (!string.IsNullOrWhiteSpace(legalEntityRefId))
        {
            lePart = legalEntityRefId.Trim();
        }

        string? scPart = string.IsNullOrWhiteSpace(scopeCode)
            ? null
            : scopeCode.Trim().ToUpperInvariant();

        return (lePart, scPart) switch
        {
            (null, null) => "DEFAULT",
            (not null, null) => $"LE:{lePart}",
            (null, not null) => $"SC:{scPart}",
            (not null, not null) => $"LE:{lePart}|SC:{scPart}"
        };
    }
}

using System.Globalization;
using System.Text;
using System.Text.RegularExpressions;
using Villsource.BuzMag.MasterData.Contracts.Constants;

namespace Villsource.BuzMag.MasterData.Domain.NumberSequences;

internal sealed record SequenceRenderContext(
    string DocumentTypeCode,
    string? Prefix,
    string? Suffix,
    string? LegalEntityCode,
    string? ScopeCode,
    DateOnly LocalDate,
    int FiscalYearStartMonth,
    long SequenceNumber,
    int PaddingLength,
    char PaddingChar);

internal static partial class SequenceFormatTemplateCompiler
{
    [GeneratedRegex(@"\{(?<name>[A-Z_]+)(?::(?<param>[0-9]+))?\}", RegexOptions.CultureInvariant)]
    private static partial Regex TokenRegex();

    private static readonly HashSet<string> AllowedParameterlessTokens = new(StringComparer.Ordinal)
    {
        "SEQ", "PREFIX", "SUFFIX", "DOC", "LE", "SCOPE", "BRANCH",
        "YYYY", "YY", "BE_YYYY", "BE_YY",
        "FY_YYYY", "FY_YY", "FY_BE_YYYY", "FY_BE_YY",
        "H", "FH", "Q", "FQ",
        "MM", "ISO_YYYY", "ISO_YY", "WW", "DD", "DDD"
    };

    internal static bool TryValidateTemplate(string? template, out string? error)
    {
        if (string.IsNullOrWhiteSpace(template))
        {
            error = "Format template cannot be empty.";
            return false;
        }

        try
        {
            ValidateTemplate(template);
            error = null;
            return true;
        }
        catch (ArgumentException ex)
        {
            error = ex.Message;
            return false;
        }
    }

    internal static void ValidateTemplate(string template)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(template);

        bool hasSequenceToken = false;
        int lastIndex = 0;

        foreach (Match match in TokenRegex().Matches(template))
        {
            string literalSegment = template[lastIndex..match.Index];
            if (literalSegment.Contains('{', StringComparison.Ordinal) || literalSegment.Contains('}', StringComparison.Ordinal))
            {
                throw new ArgumentException($"Malformed brace in format template '{template}'.", nameof(template));
            }

            string tokenName = match.Groups["name"].Value;
            string param = match.Groups["param"].Value;

            if (!AllowedParameterlessTokens.Contains(tokenName))
            {
                throw new ArgumentException($"Unknown template token '{{{tokenName}}}' in format template '{template}'.", nameof(template));
            }

            if (param.Length > 0)
            {
                if (!string.Equals(tokenName, "SEQ", StringComparison.Ordinal))
                {
                    throw new ArgumentException($"Token '{{{tokenName}}}' does not accept a parameter in template '{template}'.", nameof(template));
                }

                if (!int.TryParse(param, NumberStyles.None, CultureInfo.InvariantCulture, out int width) || width is < 1 or > 16)
                {
                    throw new ArgumentException($"Invalid sequence padding width '{param}' in token '{{SEQ:{param}}}'. Must be between 1 and 16.", nameof(template));
                }
            }

            if (string.Equals(tokenName, "SEQ", StringComparison.Ordinal))
            {
                hasSequenceToken = true;
            }

            lastIndex = match.Index + match.Length;
        }

        string tail = template[lastIndex..];
        if (tail.Contains('{', StringComparison.Ordinal) || tail.Contains('}', StringComparison.Ordinal))
        {
            throw new ArgumentException($"Malformed brace in format template '{template}'.", nameof(template));
        }

        if (!hasSequenceToken)
        {
            throw new ArgumentException("Format template must contain at least one {SEQ} or {SEQ:N} token.", nameof(template));
        }
    }

    internal static string Render(string template, SequenceRenderContext ctx)
    {
        ArgumentNullException.ThrowIfNull(ctx);

        int fiscalYear = SequencePeriodCalculator.GetFiscalYear(ctx.LocalDate, ctx.FiscalYearStartMonth);
        int fiscalMonthOffset = SequencePeriodCalculator.GetFiscalMonthIndex(ctx.LocalDate, ctx.FiscalYearStartMonth);
        int fiscalHalf = fiscalMonthOffset <= 6 ? 1 : 2;
        int fiscalQuarter = ((fiscalMonthOffset - 1) / 3) + 1;

        int calendarHalf = ctx.LocalDate.Month <= 6 ? 1 : 2;
        int calendarQuarter = ((ctx.LocalDate.Month - 1) / 3) + 1;

        int beYear = ctx.LocalDate.Year + 543;
        int fyBeYear = fiscalYear + 543;

        var dateTime = ctx.LocalDate.ToDateTime(TimeOnly.MinValue);
        int isoYear = ISOWeek.GetYear(dateTime);
        int isoWeek = ISOWeek.GetWeekOfYear(dateTime);

        var sb = new StringBuilder(template.Length + 16);
        int lastIndex = 0;

        foreach (Match match in TokenRegex().Matches(template))
        {
            sb.Append(template, lastIndex, match.Index - lastIndex);

            string tokenName = match.Groups["name"].Value;
            string param = match.Groups["param"].Value;

            string value = tokenName switch
            {
                "SEQ" => FormatSequence(ctx.SequenceNumber, param.Length > 0 ? int.Parse(param, CultureInfo.InvariantCulture) : ctx.PaddingLength, ctx.PaddingChar),
                "PREFIX" => ctx.Prefix ?? string.Empty,
                "SUFFIX" => ctx.Suffix ?? string.Empty,
                "DOC" => ctx.DocumentTypeCode,
                "LE" => ctx.LegalEntityCode ?? string.Empty,
                "SCOPE" or "BRANCH" => ctx.ScopeCode ?? string.Empty,
                "YYYY" => ctx.LocalDate.Year.ToString("0000", CultureInfo.InvariantCulture),
                "YY" => (ctx.LocalDate.Year % 100).ToString("00", CultureInfo.InvariantCulture),
                "BE_YYYY" => beYear.ToString("0000", CultureInfo.InvariantCulture),
                "BE_YY" => (beYear % 100).ToString("00", CultureInfo.InvariantCulture),
                "FY_YYYY" => fiscalYear.ToString("0000", CultureInfo.InvariantCulture),
                "FY_YY" => (fiscalYear % 100).ToString("00", CultureInfo.InvariantCulture),
                "FY_BE_YYYY" => fyBeYear.ToString("0000", CultureInfo.InvariantCulture),
                "FY_BE_YY" => (fyBeYear % 100).ToString("00", CultureInfo.InvariantCulture),
                "H" => calendarHalf.ToString(CultureInfo.InvariantCulture),
                "FH" => fiscalHalf.ToString(CultureInfo.InvariantCulture),
                "Q" => calendarQuarter.ToString(CultureInfo.InvariantCulture),
                "FQ" => fiscalQuarter.ToString(CultureInfo.InvariantCulture),
                "MM" => ctx.LocalDate.Month.ToString("00", CultureInfo.InvariantCulture),
                "ISO_YYYY" => isoYear.ToString("0000", CultureInfo.InvariantCulture),
                "ISO_YY" => (isoYear % 100).ToString("00", CultureInfo.InvariantCulture),
                "WW" => isoWeek.ToString("00", CultureInfo.InvariantCulture),
                "DD" => ctx.LocalDate.Day.ToString("00", CultureInfo.InvariantCulture),
                "DDD" => ctx.LocalDate.DayOfYear.ToString("000", CultureInfo.InvariantCulture),
                _ => throw new InvalidOperationException($"Unsupported token '{tokenName}'.")
            };

            sb.Append(value);
            lastIndex = match.Index + match.Length;
        }

        sb.Append(template, lastIndex, template.Length - lastIndex);
        return sb.ToString();
    }

    private static string FormatSequence(long seq, int width, char padChar) =>
        seq.ToString(CultureInfo.InvariantCulture).PadLeft(width, padChar);
}

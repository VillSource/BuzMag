namespace Villsource.BuzMag.MasterData.Contracts.Constants;

public sealed record SequenceTemplateTokenInfo(
    string Token,
    string Category,
    string Description,
    string SampleOutput,
    bool RequiresParameter = false);

public static class SequenceTemplateTokens
{
    public static IReadOnlyList<SequenceTemplateTokenInfo> All { get; } =
    [
        new("{SEQ}", "Sequence", "Running number padded with Rule.PaddingChar to Rule.PaddingLength.", "0042"),
        new("{SEQ:N}", "Sequence", "Running number padded to explicit width N (1..16).", "000042", RequiresParameter: true),
        new("{PREFIX}", "Static", "Rule prefix text (empty if null).", "INV"),
        new("{SUFFIX}", "Static", "Rule suffix text (empty if null).", "TH"),
        new("{DOC}", "Context", "Document type code.", "INV"),
        new("{LE}", "Context", "Legal entity code from caller or rule.", "BUZMAG"),
        new("{SCOPE}", "Context", "Branch / warehouse / scope code from caller or rule.", "00000"),
        new("{BRANCH}", "Context", "Alias for {SCOPE}.", "00000"),
        new("{YYYY}", "Gregorian Date", "4-digit Gregorian year.", "2026"),
        new("{YY}", "Gregorian Date", "2-digit Gregorian year.", "26"),
        new("{BE_YYYY}", "Buddhist Era", "4-digit Thai Buddhist Era year (Year + 543).", "2569"),
        new("{BE_YY}", "Buddhist Era", "2-digit Thai Buddhist Era year.", "69"),
        new("{FY_YYYY}", "Fiscal Calendar", "4-digit fiscal year (Gregorian).", "2026"),
        new("{FY_YY}", "Fiscal Calendar", "2-digit fiscal year (Gregorian).", "26"),
        new("{FY_BE_YYYY}", "Fiscal Calendar", "4-digit fiscal year (Buddhist Era).", "2569"),
        new("{FY_BE_YY}", "Fiscal Calendar", "2-digit fiscal year (Buddhist Era).", "69"),
        new("{H}", "Period", "Calendar half-year (1 or 2).", "2"),
        new("{FH}", "Period", "Fiscal half-year (1 or 2).", "1"),
        new("{Q}", "Period", "Calendar quarter (1..4).", "4"),
        new("{FQ}", "Period", "Fiscal quarter (1..4).", "3"),
        new("{MM}", "Gregorian Date", "2-digit month (01..12).", "12"),
        new("{ISO_YYYY}", "ISO Week", "4-digit ISO-8601 week-numbering year.", "2026"),
        new("{ISO_YY}", "ISO Week", "2-digit ISO-8601 week-numbering year.", "26"),
        new("{WW}", "ISO Week", "2-digit week number (01..53).", "52"),
        new("{DD}", "Gregorian Date", "2-digit day of month (01..31).", "25"),
        new("{DDD}", "Gregorian Date", "3-digit day of year (001..366).", "359")
    ];
}

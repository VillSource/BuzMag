using Shouldly;
using Villsource.BuzMag.MasterData.Contracts.Constants;
using Villsource.BuzMag.MasterData.Domain.NumberSequences;
using Xunit;

namespace Villsource.BuzMag.MasterData.Tests.Domain;

public sealed class SequenceFormatAndPeriodTests
{
    [Fact]
    public void Template_Should_Render_Gregorian_BuddhistEra_And_Fiscal_Tokens()
    {
        var ctx = new SequenceRenderContext(
            DocumentTypeCode: "INV",
            Prefix: "INV",
            Suffix: "TH",
            LegalEntityCode: "BUZMAG",
            ScopeCode: "00001",
            LocalDate: new DateOnly(2026, 12, 25),
            FiscalYearStartMonth: 10,
            SequenceNumber: 42,
            PaddingLength: 4,
            PaddingChar: '0');

        string result = SequenceFormatTemplateCompiler.Render(
            "{PREFIX}-{LE}-{SCOPE}-{YYYY}{MM}-{BE_YY}-FY{FY_BE_YY}H{FH}Q{FQ}-{SEQ:5}-{SUFFIX}",
            ctx);

        result.ShouldBe("INV-BUZMAG-00001-202612-69-FY70H1Q1-00042-TH");
    }

    [Fact]
    public void Template_Should_Reject_Missing_Sequence_Or_Unknown_Token()
    {
        Should.Throw<ArgumentException>(() => SequenceFormatTemplateCompiler.ValidateTemplate("INV-{YYYY}-{MM}"));
        Should.Throw<ArgumentException>(() => SequenceFormatTemplateCompiler.ValidateTemplate("INV-{UNKNOWN}-{SEQ}"));
        Should.Throw<ArgumentException>(() => SequenceFormatTemplateCompiler.ValidateTemplate("INV-{SEQ:20}"));
        Should.Throw<ArgumentException>(() => SequenceFormatTemplateCompiler.ValidateTemplate("INV-{YYYY:4}-{SEQ}"));
    }

    [Theory]
    [InlineData("NEVER", 2026, 12, 25, 1, false, 1, "GLOBAL")]
    [InlineData("YEARLY", 2026, 12, 25, 1, false, 1, "Y:2026")]
    [InlineData("FISCAL_YEARLY", 2026, 10, 1, 10, false, 1, "FY:2027")]
    [InlineData("FISCAL_YEARLY", 2026, 9, 30, 10, false, 1, "FY:2026")]
    [InlineData("HALF_YEARLY", 2026, 6, 30, 1, false, 1, "HY:2026-H1")]
    [InlineData("HALF_YEARLY", 2026, 7, 1, 1, false, 1, "HY:2026-H2")]
    [InlineData("HALF_YEARLY", 2026, 10, 1, 10, true, 1, "FHY:2027-H1")]
    [InlineData("HALF_YEARLY", 2027, 4, 1, 10, true, 1, "FHY:2027-H2")]
    [InlineData("QUARTERLY", 2026, 12, 25, 1, false, 1, "Q:2026-Q4")]
    [InlineData("QUARTERLY", 2026, 10, 15, 10, true, 1, "FQ:2027-Q1")]
    [InlineData("MONTHLY", 2026, 12, 25, 1, false, 1, "M:2026-12")]
    [InlineData("WEEKLY", 2026, 12, 25, 1, false, 1, "W:2026-W52")]
    [InlineData("DAILY", 2026, 12, 25, 1, false, 1, "D:2026-12-25")]
    public void PeriodBucketKey_Should_Match_All_Eight_Reset_Policies(
        string policyKey,
        int year,
        int month,
        int day,
        int fiscalStartMonth,
        bool useFiscalSub,
        int resetDayOfWeek,
        string expectedBucket)
    {
        var policy = SequenceResetPolicy.FromKey(policyKey);
        string bucket = SequencePeriodCalculator.ComputePeriodBucketKey(
            policy,
            new DateOnly(year, month, day),
            fiscalStartMonth,
            useFiscalSub,
            resetDayOfWeek);

        bucket.ShouldBe(expectedBucket);
    }

    [Fact]
    public void LocalDate_Should_Respect_Bangkok_Midnight_Vs_Utc()
    {
        // 2026-12-31 18:00 UTC == 2027-01-01 01:00 Asia/Bangkok
        var utc = new DateTimeOffset(2026, 12, 31, 18, 0, 0, TimeSpan.Zero);
        SequencePeriodCalculator.ToLocalDate(utc, "Asia/Bangkok").ShouldBe(new DateOnly(2027, 1, 1));
        SequencePeriodCalculator.ToLocalDate(utc, "UTC").ShouldBe(new DateOnly(2026, 12, 31));
    }
}

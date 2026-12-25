using FSH.Framework.Core.Exceptions;
using Microsoft.EntityFrameworkCore;
using Shouldly;
using Villsource.BuzMag.MasterData.Contracts.Constants;
using Villsource.BuzMag.MasterData.Contracts.Services;
using Villsource.BuzMag.MasterData.Domain.NumberSequences;
using Villsource.BuzMag.MasterData.Services;
using Villsource.BuzMag.MasterData.Tests.Support;
using Xunit;

namespace Villsource.BuzMag.MasterData.Tests.Services;

public sealed class NumberSequenceGeneratorServiceTests
{
    [Fact]
    public async Task GenerateNext_Should_Respect_Specificity_And_Reset_Per_Period_And_Scope()
    {
        using var db = MasterDataTestDbFactory.Create();
        var defaultRule = NumberSequenceRule.Create(
            "INV_DEFAULT", "Invoice Default", "Invoice Default", "INV",
            "{PREFIX}-{YYYY}{MM}-{SEQ:4}", SequenceResetPolicy.Monthly,
            prefix: "INV", isDefaultForDocumentType: true);

        var leRule = NumberSequenceRule.Create(
            "INV_ZAP", "Zap Invoice", "Zap Invoice", "INV",
            "{PREFIX}-{LE}-{SCOPE}-H{FH}-{SEQ:3}", SequenceResetPolicy.HalfYearly,
            legalEntityRefId: "LE-ZAP-01", legalEntityCode: "ZAP",
            prefix: "ZINV", fiscalYearStartMonth: 1, useFiscalCalendarForSubPeriods: false,
            separateCounterPerScope: true);

        db.NumberSequenceRules.AddRange(defaultRule, leRule);
        await db.SaveChangesAsync();

        var generator = new NumberSequenceGeneratorService(db);

        // Tenant default (no LE)
        var def1 = await generator.GenerateNextAsync(new NumberGenerationRequest("INV", new DateTimeOffset(2026, 12, 1, 10, 0, 0, TimeSpan.Zero)));
        def1.FormattedNumber.ShouldBe("INV-202612-0001");

        // ZAP Branch 00000 H2
        var zapH2B0_1 = await generator.GenerateNextAsync(new NumberGenerationRequest("INV", new DateTimeOffset(2026, 12, 10, 10, 0, 0, TimeSpan.Zero), "LE-ZAP-01", "ZAP", "00000"));
        var zapH2B0_2 = await generator.GenerateNextAsync(new NumberGenerationRequest("INV", new DateTimeOffset(2026, 12, 11, 10, 0, 0, TimeSpan.Zero), "LE-ZAP-01", "ZAP", "00000"));
        zapH2B0_1.FormattedNumber.ShouldBe("ZINV-ZAP-00000-H2-001");
        zapH2B0_2.FormattedNumber.ShouldBe("ZINV-ZAP-00000-H2-002");

        // ZAP Branch 00001 gets independent counter bucket
        var zapH2B1_1 = await generator.GenerateNextAsync(new NumberGenerationRequest("INV", new DateTimeOffset(2026, 12, 12, 10, 0, 0, TimeSpan.Zero), "LE-ZAP-01", "ZAP", "00001"));
        zapH2B1_1.FormattedNumber.ShouldBe("ZINV-ZAP-00001-H2-001");

        // Backdated H1 generation does NOT disturb H2 counter
        var zapH1B0_1 = await generator.GenerateNextAsync(new NumberGenerationRequest("INV", new DateTimeOffset(2026, 6, 30, 10, 0, 0, TimeSpan.Zero), "LE-ZAP-01", "ZAP", "00000"));
        var zapH2B0_3 = await generator.GenerateNextAsync(new NumberGenerationRequest("INV", new DateTimeOffset(2026, 12, 15, 10, 0, 0, TimeSpan.Zero), "LE-ZAP-01", "ZAP", "00000"));
        zapH1B0_1.FormattedNumber.ShouldBe("ZINV-ZAP-00000-H1-001");
        zapH2B0_3.FormattedNumber.ShouldBe("ZINV-ZAP-00000-H2-003");
    }

    [Fact]
    public async Task GenerateBatch_And_OverflowThrow_Should_Work()
    {
        using var db = MasterDataTestDbFactory.Create();
        db.NumberSequenceRules.Add(NumberSequenceRule.Create(
            "DO_THROW", "DO Limited", "DO Limited", "DO",
            "DO-{SEQ:2}", SequenceResetPolicy.Never,
            startNumber: 1, incrementBy: 1, paddingLength: 2,
            maxNumber: 3, overflowPolicy: SequenceOverflowPolicy.Throw,
            isDefaultForDocumentType: true));
        await db.SaveChangesAsync();

        var generator = new NumberSequenceGeneratorService(db);

        var batch = await generator.GenerateBatchAsync(new NumberBatchGenerationRequest("DO", 3));
        batch.Select(b => b.FormattedNumber).ShouldBe(["DO-01", "DO-02", "DO-03"]);

        await Should.ThrowAsync<CustomException>(async () =>
            await generator.GenerateNextAsync(new NumberGenerationRequest("DO")));
    }

    [Fact]
    public async Task Preview_Should_Not_Mutate_Counters()
    {
        using var db = MasterDataTestDbFactory.Create();
        var generator = new NumberSequenceGeneratorService(db);

        var preview = await generator.PreviewAsync(new NumberSequencePreviewRequest(
            DocumentTypeCode: "SO",
            FormatTemplate: "{PREFIX}/{BE_YY}/{WW}/{SEQ:4}",
            ResetPolicy: "WEEKLY",
            Prefix: "SO",
            ReferenceTimestamp: new DateTimeOffset(2026, 12, 25, 0, 0, 0, TimeSpan.Zero),
            SampleSequenceNumber: 7));

        preview.FormattedSample.ShouldBe("SO/69/52/0007");
        preview.PeriodBucketKey.ShouldBe("W:2026-W52");
        (await db.NumberSequenceCounters.CountAsync()).ShouldBe(0);
    }
}

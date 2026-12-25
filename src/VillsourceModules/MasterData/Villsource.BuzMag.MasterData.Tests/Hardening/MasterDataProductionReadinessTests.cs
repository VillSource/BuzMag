using System.Net;
using System.Security.Claims;
using FluentValidation;
using FSH.Framework.Core.Context;
using FSH.Framework.Core.Exceptions;
using FSH.Framework.Persistence;
using FSH.Framework.Shared.Persistence;
using Mediator;
using Microsoft.EntityFrameworkCore;
using Shouldly;
using Villsource.BuzMag.MasterData.Contracts.Constants;
using Villsource.BuzMag.MasterData.Contracts.Services;
using Villsource.BuzMag.MasterData.Contracts.v1.Currencies;
using Villsource.BuzMag.MasterData.Contracts.v1.ExchangeRates;
using Villsource.BuzMag.MasterData.Contracts.v1.Geography;
using Villsource.BuzMag.MasterData.Contracts.v1.LookupOptions.Queries;
using Villsource.BuzMag.MasterData.Contracts.v1.NumberSequences;
using Villsource.BuzMag.MasterData.Contracts.v1.TimeZones;
using Villsource.BuzMag.MasterData.Contracts.v1.UnitsOfMeasure;
using Villsource.BuzMag.MasterData.Data;
using Villsource.BuzMag.MasterData.Data.Seed;
using Villsource.BuzMag.MasterData.Domain.Currencies;
using Villsource.BuzMag.MasterData.Domain.ExchangeRates;
using Villsource.BuzMag.MasterData.Domain.Geography;
using Villsource.BuzMag.MasterData.Domain.Languages;
using Villsource.BuzMag.MasterData.Domain.NumberSequences;
using Villsource.BuzMag.MasterData.Domain.TimeZones;
using Villsource.BuzMag.MasterData.Domain.UnitsOfMeasure;
using Villsource.BuzMag.MasterData.Features.v1.Currencies.Queries;
using Villsource.BuzMag.MasterData.Features.v1.ExchangeRates.Commands;
using Villsource.BuzMag.MasterData.Features.v1.Geography.Commands;
using Villsource.BuzMag.MasterData.Features.v1.LookupOptions.Queries;
using Villsource.BuzMag.MasterData.Features.v1.NumberSequences.Commands;
using Villsource.BuzMag.MasterData.Features.v1.TimeZones.Queries;
using Villsource.BuzMag.MasterData.Features.v1.UnitsOfMeasure.Commands;
using Villsource.BuzMag.MasterData.Services;
using Villsource.BuzMag.MasterData.Tests.Support;
using Xunit;

namespace Villsource.BuzMag.MasterData.Tests.Hardening;

public sealed class MasterDataProductionReadinessTests
{
    [Fact]
    public void MasterDataDbContext_Model_Should_Enforce_Global_Iso_And_Tenant_Isolation()
    {
        using var db = MasterDataTestDbFactory.Create();
        var model = db.Model;

        var entityTypes = model.GetEntityTypes().ToList();
        entityTypes.Count.ShouldBe(13);

        Type[] globalTypes = [typeof(Currency), typeof(Country), typeof(Region), typeof(Language), typeof(IsoTimeZone)];
        foreach (var entityType in entityTypes)
        {
            var multiTenantAnnotation = entityType.FindAnnotation("Finbuckle:MultiTenant");
            if (globalTypes.Contains(entityType.ClrType))
            {
                (multiTenantAnnotation?.Value is not true).ShouldBeTrue(
                    $"Global ISO entity '{entityType.ClrType.Name}' must NOT be tenant-isolated.");
            }
            else
            {
                multiTenantAnnotation.ShouldNotBeNull($"Entity '{entityType.ClrType.Name}' must be multi-tenant.");
                multiTenantAnnotation!.Value.ShouldBe(true);
            }
        }

        var counterEntity = model.FindEntityType(typeof(NumberSequenceCounter));
        counterEntity.ShouldNotBeNull();

        var bucketIndex = counterEntity!.GetIndexes()
            .FirstOrDefault(i => i.IsUnique
                && i.Properties.Select(p => p.Name).SequenceEqual(["TenantId", "RuleId", "ScopeBucketKey", "PeriodBucketKey"]));

        bucketIndex.ShouldNotBeNull("NumberSequenceCounter must define a unique index on (TenantId, RuleId, ScopeBucketKey, PeriodBucketKey) for PostgreSQL ON CONFLICT.");
    }

    [Fact]
    public async Task DefaultSeeder_Should_Share_Global_Iso_And_Isolate_Tenant_Defaults_On_Shared_Database()
    {
        string sharedDbName = $"masterdata-multitenant-{Guid.NewGuid():N}";

        using var tenantA = MasterDataTestDbFactory.Create(sharedDbName, "tenant-a");
        var seedA = await MasterDataDefaultSeeder.SeedAllAsync(tenantA, CancellationToken.None);
        seedA.CurrenciesAdded.ShouldBeGreaterThanOrEqualTo(150);
        seedA.CountriesAdded.ShouldBeGreaterThanOrEqualTo(249);
        seedA.RegionsAdded.ShouldBeGreaterThan(3000);
        seedA.LanguagesAdded.ShouldBeGreaterThanOrEqualTo(180);

        // Tenant B on the SAME database shares global ISO rows (0 added) while getting its own independent tenant defaults
        using var tenantB = MasterDataTestDbFactory.Create(sharedDbName, "tenant-b");
        var seedB = await MasterDataDefaultSeeder.SeedAllAsync(tenantB, CancellationToken.None);
        seedB.CurrenciesAdded.ShouldBe(0);
        seedB.CountriesAdded.ShouldBe(0);
        seedB.RegionsAdded.ShouldBe(0);
        seedB.LanguagesAdded.ShouldBe(0);
        seedB.UnitsOfMeasureAdded.ShouldBe(seedA.UnitsOfMeasureAdded);
        seedB.UomConversionsAdded.ShouldBe(seedA.UomConversionsAdded);
        seedB.TaxCodesAdded.ShouldBe(seedA.TaxCodesAdded);
        seedB.PaymentTermsAdded.ShouldBe(seedA.PaymentTermsAdded);
        seedB.PaymentMethodsAdded.ShouldBe(seedA.PaymentMethodsAdded);
        seedB.NumberSequencesAdded.ShouldBe(seedA.NumberSequencesAdded);

        // Tenant-scoped UoM isolation check: creating a custom UoM in Tenant A must not appear in Tenant B
        var customUomInA = UnitOfMeasure.Create("XTS", "Test A", "Test A", "t", UomDimension.Count, isSystemSeeded: false);
        tenantA.UnitsOfMeasure.Add(customUomInA);
        await tenantA.SaveChangesAsync();

        (await tenantA.UnitsOfMeasure.AnyAsync(u => u.Code == "XTS")).ShouldBeTrue();
        (await tenantB.UnitsOfMeasure.AnyAsync(u => u.Code == "XTS")).ShouldBeFalse();
    }

    [Fact]
    public async Task DefaultSeeder_Should_Handle_Concurrent_Requests_For_Same_Tenant_Without_Duplicates()
    {
        string sharedDbName = $"masterdata-concurrent-seed-{Guid.NewGuid():N}";
        string tenantId = $"tenant-conc-{Guid.NewGuid():N}";

        var tasks = Enumerable.Range(0, 8).Select(async _ =>
        {
            using var db = MasterDataTestDbFactory.Create(sharedDbName, tenantId);
            return await MasterDataDefaultSeeder.SeedAllAsync(db, CancellationToken.None);
        });

        var results = await Task.WhenAll(tasks);

        using var verifyDb = MasterDataTestDbFactory.Create(sharedDbName, tenantId);
        int currencyCount = await verifyDb.Currencies.CountAsync();
        results.Sum(r => r.CurrenciesAdded).ShouldBe(currencyCount);
        currencyCount.ShouldBeGreaterThanOrEqualTo(150);

        int countryCount = await verifyDb.Countries.CountAsync();
        results.Sum(r => r.CountriesAdded).ShouldBe(countryCount);
        countryCount.ShouldBeGreaterThanOrEqualTo(249);
    }

    [Fact]
    public async Task NumberSequenceGenerator_Should_Produce_50_Unique_Contiguous_Numbers_Under_Concurrency()
    {
        string sharedDbName = $"masterdata-concurrent-seq-{Guid.NewGuid():N}";
        string tenantId = $"tenant-seq-{Guid.NewGuid():N}";

        using (var seedDb = MasterDataTestDbFactory.Create(sharedDbName, tenantId))
        {
            await MasterDataDefaultSeeder.SeedAllAsync(seedDb, CancellationToken.None);
        }

        var fixedTs = new DateTimeOffset(2026, 12, 25, 10, 0, 0, TimeSpan.FromHours(7));
        var tasks = Enumerable.Range(0, 50).Select(async _ =>
        {
            using var db = MasterDataTestDbFactory.Create(sharedDbName, tenantId);
            var svc = new NumberSequenceGeneratorService(db);
            return await svc.GenerateNextAsync(new NumberGenerationRequest("INV", ReferenceTimestamp: fixedTs));
        });

        var generated = await Task.WhenAll(tasks);

        generated.Select(x => x.SequenceNumber).OrderBy(x => x).ShouldBe(Enumerable.Range(1, 50).Select(i => (long)i));
        generated.Select(x => x.FormattedNumber).Distinct().Count().ShouldBe(50);

        using var verifyDb = MasterDataTestDbFactory.Create(sharedDbName, tenantId);
        var counter = await verifyDb.NumberSequenceCounters.SingleAsync();
        counter.LastValue.ShouldBe(50);
        counter.AllocatedCount.ShouldBe(50);
        counter.LastFormattedNumber.ShouldNotBeNullOrWhiteSpace();
    }

    [Fact]
    public async Task UomConversionService_Should_Support_3Hop_BFS_And_Reject_Inactive_Units()
    {
        using var db = MasterDataTestDbFactory.Create();
        await MasterDataDefaultSeeder.SeedAllAsync(db, CancellationToken.None);

        var svc = new UomConversionService(db);

        var result = await svc.ConvertAsync(1m, "TON", "MG");
        result.ConvertedQuantity.ShouldBe(1_000_000_000m);
        result.ConversionPath.ShouldBe("TON -> KG -> G -> MG");

        var mg = await db.UnitsOfMeasure.SingleAsync(u => u.Code == "MG");
        mg.Deactivate();
        await db.SaveChangesAsync();

        await Should.ThrowAsync<InvalidOperationException>(() => svc.ConvertAsync(1m, "TON", "MG").AsTask());
    }

    [Fact]
    public async Task CurrencyExchangeService_Should_Convert_Direct_And_Inverse_Rates()
    {
        using var db = MasterDataTestDbFactory.Create();
        await MasterDataDefaultSeeder.SeedAllAsync(db, CancellationToken.None);

        var eur = await db.Currencies.SingleAsync(c => c.Code == "EUR");
        var thb = await db.Currencies.SingleAsync(c => c.Code == "THB");

        var eff = new DateOnly(2026, 12, 1);
        db.ExchangeRates.Add(ExchangeRate.Create(eur.Id, thb.Id, ExchangeRateType.Spot, 38.00m, eff));
        await db.SaveChangesAsync();

        var fx = new CurrencyExchangeService(db);
        var direct = await fx.ConvertAsync(100m, "EUR", "THB", new DateOnly(2026, 12, 25));
        direct.ConvertedAmount.ShouldBe(3_800m);
        direct.UsedInverseRate.ShouldBeFalse();

        var inverse = await fx.ConvertAsync(3_800m, "THB", "EUR", new DateOnly(2026, 12, 25));
        inverse.ConvertedAmount.ShouldBe(100m);
        inverse.UsedInverseRate.ShouldBeTrue();
    }

    [Fact]
    public async Task BulkUpsertExchangeRates_Should_Batch_Upsert_And_Deduplicate_In_Single_Request()
    {
        using var db = MasterDataTestDbFactory.Create();
        await MasterDataDefaultSeeder.SeedAllAsync(db, CancellationToken.None);

        var handler = new BulkUpsertExchangeRatesCommandHandler(db);
        var date = new DateOnly(2026, 12, 20);

        int firstCount = await handler.Handle(new BulkUpsertExchangeRatesCommand([
            new UpsertExchangeRateItem("USD", "THB", "SPOT", 34.50m, date),
            new UpsertExchangeRateItem("USD", "THB", "SPOT", 35.25m, date),
            new UpsertExchangeRateItem("EUR", "THB", "SPOT", 38.10m, date)
        ]), CancellationToken.None);

        firstCount.ShouldBe(2);
        (await db.ExchangeRates.CountAsync()).ShouldBe(2);

        int secondCount = await handler.Handle(new BulkUpsertExchangeRatesCommand([
            new UpsertExchangeRateItem("USD", "THB", "SPOT", 35.90m, date)
        ]), CancellationToken.None);

        secondCount.ShouldBe(1);
        (await db.ExchangeRates.CountAsync()).ShouldBe(2);

        var usdId = (await db.Currencies.SingleAsync(c => c.Code == "USD")).Id;
        var rate = await db.ExchangeRates.SingleAsync(r => r.BaseCurrencyId == usdId);
        rate.Rate.ShouldBe(35.90m);
    }

    [Fact]
    public async Task SearchAndLookup_Should_Apply_Dynamic_Sort_And_Fallback_Safely()
    {
        using var db = MasterDataTestDbFactory.Create();
        await MasterDataDefaultSeeder.SeedAllAsync(db, CancellationToken.None);

        var searchHandler = new SearchCurrenciesQueryHandler(db);
        var asc = await searchHandler.Handle(new SearchCurrenciesQuery(PageNumber: 1, PageSize: 5, Sort: "code"), CancellationToken.None);
        var desc = await searchHandler.Handle(new SearchCurrenciesQuery(PageNumber: 1, PageSize: 5, Sort: "-code"), CancellationToken.None);
        var invalidSort = await searchHandler.Handle(new SearchCurrenciesQuery(PageNumber: 1, PageSize: 5, Sort: "nonExistentColumn"), CancellationToken.None);

        string.Compare(asc.Items.First().Code, desc.Items.First().Code, StringComparison.Ordinal).ShouldBeLessThan(0);
        invalidSort.Items.Count.ShouldBe(5);

        var lookupHandler = new GetCurrencyLookupOptionsQueryHandler(db);
        var lookupDesc = await lookupHandler.Handle(new GetCurrencyLookupOptionsQuery(PageNumber: 1, PageSize: 5, Sort: "-code"), CancellationToken.None);
        lookupDesc.Items.First().Value.ShouldBe(desc.Items.First().Code);
        lookupDesc.Items.First().Metadata["code"].ShouldBe(desc.Items.First().Code);
    }

    [Fact]
    public async Task Geography_Should_Reject_CrossCountry_Parent_And_Hierarchy_Cycles()
    {
        using var db = MasterDataTestDbFactory.Create();
        await MasterDataDefaultSeeder.SeedAllAsync(db, CancellationToken.None);

        var th = await db.Countries.SingleAsync(c => c.Alpha2Code == "TH");
        var us = await db.Countries.SingleAsync(c => c.Alpha2Code == "US");
        var bkk = await db.Regions.SingleAsync(r => r.CountryId == th.Id && r.Code == "TH-10");

        var createRegion = new CreateRegionCommandHandler(db);
        var updateRegion = new UpdateRegionCommandHandler(db);

        await Should.ThrowAsync<InvalidOperationException>(() => createRegion.Handle(
            new CreateRegionCommand(us.Alpha2Code, "US-BAD", "Bad", "Bad", "STATE", ParentRegionCode: bkk.Code),
            CancellationToken.None).AsTask());

        string parentCode = await createRegion.Handle(new CreateRegionCommand(us.Alpha2Code, "US-P1", "Parent", "Parent", "STATE"), CancellationToken.None);
        string childCode = await createRegion.Handle(new CreateRegionCommand(us.Alpha2Code, "US-C1", "Child", "Child", "MUNICIPALITY", ParentRegionCode: parentCode), CancellationToken.None);
        string grandChildCode = await createRegion.Handle(new CreateRegionCommand(us.Alpha2Code, "US-G1", "Grandchild", "Grandchild", "DISTRICT", ParentRegionCode: childCode), CancellationToken.None);

        await Should.ThrowAsync<InvalidOperationException>(() => updateRegion.Handle(
            new UpdateRegionCommand(parentCode, "Parent", "Parent", "STATE", ParentRegionCode: grandChildCode),
            CancellationToken.None).AsTask());
    }

    [Fact]
    public async Task NumberSequence_Should_Clear_Previous_TenantDefault_And_Validators_Should_Validate_Config()
    {
        using var db = MasterDataTestDbFactory.Create();
        await MasterDataDefaultSeeder.SeedAllAsync(db, CancellationToken.None);

        var oldDefault = await db.NumberSequenceRules.SingleAsync(r => r.Code == "INV_DEFAULT");
        oldDefault.IsDefaultForDocumentType.ShouldBeTrue();

        var createHandler = new CreateNumberSequenceRuleCommandHandler(db);
        await createHandler.Handle(new CreateNumberSequenceRuleCommand(
            Code: "INV_NEW_DEFAULT",
            Name: "New Invoice Default",
            InternationalName: "New Invoice Default",
            DocumentTypeCode: "INV",
            FormatTemplate: "INV-{YYYY}-{SEQ:5}",
            ResetPolicy: "YEARLY",
            IsDefaultForDocumentType: true), CancellationToken.None);

        var refreshedOld = await db.NumberSequenceRules.AsNoTracking().SingleAsync(r => r.Code == "INV_DEFAULT");
        var refreshedNew = await db.NumberSequenceRules.AsNoTracking().SingleAsync(r => r.Code == "INV_NEW_DEFAULT");
        refreshedOld.IsDefaultForDocumentType.ShouldBeFalse();
        refreshedNew.IsDefaultForDocumentType.ShouldBeTrue();

        var validator = new CreateNumberSequenceRuleCommandValidator();
        var badTemplate = await validator.ValidateAsync(new CreateNumberSequenceRuleCommand(
            Code: "BAD1", Name: "Bad", InternationalName: "Bad", DocumentTypeCode: "INV",
            FormatTemplate: "INV-{YYYY}", ResetPolicy: "YEARLY"));
        badTemplate.IsValid.ShouldBeFalse();

        var badTz = await validator.ValidateAsync(new CreateNumberSequenceRuleCommand(
            Code: "BAD2", Name: "Bad", InternationalName: "Bad", DocumentTypeCode: "INV",
            FormatTemplate: "INV-{SEQ:4}", ResetPolicy: "YEARLY", TimeZoneId: "Not/A_Real_Zone"));
        badTz.IsValid.ShouldBeFalse();

        var badRange = await validator.ValidateAsync(new CreateNumberSequenceRuleCommand(
            Code: "BAD3", Name: "Bad", InternationalName: "Bad", DocumentTypeCode: "INV",
            FormatTemplate: "INV-{SEQ:4}", ResetPolicy: "YEARLY", StartNumber: 100, MaxNumber: 50));
        badRange.IsValid.ShouldBeFalse();
    }

    [Fact]
    public async Task Delete_Handlers_Should_Block_Referenced_Entities_And_Record_DeletedBy()
    {
        using var db = MasterDataTestDbFactory.Create();
        await MasterDataDefaultSeeder.SeedAllAsync(db, CancellationToken.None);

        var actorId = Guid.CreateVersion7();
        var actor = new StubCurrentUser(actorId);

        var createUom = new CreateUnitOfMeasureCommandHandler(db);
        string usedCode = await createUom.Handle(new CreateUnitOfMeasureCommand("ZZU", "Used", "Used", "u", "COUNT"), CancellationToken.None);
        string freeCode = await createUom.Handle(new CreateUnitOfMeasureCommand("ZZF", "Free", "Free", "f", "COUNT"), CancellationToken.None);

        var createConv = new CreateUomConversionCommandHandler(db);
        await createConv.Handle(new CreateUomConversionCommand("ZZU", "PCS", 10m), CancellationToken.None);

        var deleteUom = new DeleteUnitOfMeasureCommandHandler(db, actor);
        var conflict = await Should.ThrowAsync<CustomException>(() => deleteUom.Handle(new DeleteUnitOfMeasureCommand(usedCode), CancellationToken.None).AsTask());
        conflict.StatusCode.ShouldBe(HttpStatusCode.Conflict);

        await deleteUom.Handle(new DeleteUnitOfMeasureCommand(freeCode), CancellationToken.None);
        var deleted = await db.UnitsOfMeasure.IgnoreQueryFilters([QueryFilters.SoftDelete]).SingleAsync(u => u.Code == freeCode);
        deleted.IsDeleted.ShouldBeTrue();
        deleted.DeletedBy.ShouldBe(actorId.ToString());
    }

    [Fact]
    public void Every_Command_And_Paginated_Query_Handler_Should_Have_A_FluentValidator()
    {
        var assembly = typeof(MasterDataModule).Assembly;
        var validatorTargets = assembly.GetTypes()
            .Where(t => !t.IsAbstract && !t.IsInterface)
            .SelectMany(t => t.GetInterfaces())
            .Where(i => i.IsGenericType && i.GetGenericTypeDefinition() == typeof(IValidator<>))
            .Select(i => i.GetGenericArguments()[0])
            .ToHashSet();

        var missing = new List<string>();
        foreach (var type in assembly.GetTypes().Where(t => !t.IsAbstract && !t.IsInterface))
        {
            foreach (var iface in type.GetInterfaces().Where(i => i.IsGenericType))
            {
                var def = iface.GetGenericTypeDefinition();
                if (def == typeof(ICommandHandler<,>) || def == typeof(ICommandHandler<>))
                {
                    var reqType = iface.GetGenericArguments()[0];
                    if (!validatorTargets.Contains(reqType))
                    {
                        missing.Add(reqType.Name);
                    }
                }
                else if (def == typeof(IQueryHandler<,>) || def == typeof(IRequestHandler<,>))
                {
                    var reqType = iface.GetGenericArguments()[0];
                    var respType = iface.GetGenericArguments()[1];
                    if (respType.IsGenericType && respType.GetGenericTypeDefinition() == typeof(PagedResponse<>)
                        && !validatorTargets.Contains(reqType))
                    {
                        missing.Add(reqType.Name);
                    }
                }
            }
        }

        missing.ShouldBeEmpty($"Missing FluentValidation validators for: {string.Join(", ", missing)}");
    }

    [Fact]
    public async Task TimeZone_Queries_And_Lookup_Should_Filter_And_Return_Metadata()
    {
        using var db = MasterDataTestDbFactory.Create();
        await MasterDataDefaultSeeder.SeedAllAsync(db, CancellationToken.None);

        var getHandler = new GetTimeZoneByCodeQueryHandler(db);
        var bangkok = await getHandler.Handle(new GetTimeZoneByCodeQuery("asia/bangkok"), CancellationToken.None);
        bangkok.Code.ShouldBe("Asia/Bangkok");
        bangkok.CountryCode.ShouldBe("TH");
        bangkok.UtcOffsetLabel.ShouldBe("UTC+07:00");

        await Should.ThrowAsync<NotFoundException>(
            () => getHandler.Handle(new GetTimeZoneByCodeQuery("Mars/Olympus_Mons"), CancellationToken.None).AsTask());

        var searchHandler = new SearchTimeZonesQueryHandler(db);
        var byCountry = await searchHandler.Handle(
            new SearchTimeZonesQuery(CountryCode: "TH", PageSize: 20),
            CancellationToken.None);
        byCountry.Items.ShouldNotBeEmpty();
        byCountry.Items.ShouldContain(t => t.Code == "Asia/Bangkok");

        var byOffset = await searchHandler.Handle(
            new SearchTimeZonesQuery(BaseUtcOffsetMinutes: 420, Keyword: "Bangkok"),
            CancellationToken.None);
        byOffset.Items.Count.ShouldBe(1);

        var lookupHandler = new GetTimeZoneLookupOptionsQueryHandler(db);
        var lookup = await lookupHandler.Handle(
            new GetTimeZoneLookupOptionsQuery(Keyword: "Bangkok", CountryCode: "TH", PageSize: 10),
            CancellationToken.None);
        lookup.Items.Count.ShouldBe(1);
        var item = lookup.Items.Single();
        item.Value.ShouldBe("Asia/Bangkok");
        item.Label.ShouldContain("UTC+07:00");
        item.Metadata.ShouldNotBeNull();
        item.Metadata!["countryCode"].ShouldBe("TH");
        item.Metadata["windowsId"].ShouldBe("SE Asia Standard Time");
        item.Metadata["baseUtcOffsetMinutes"].ShouldBe(420);
    }

    private sealed class StubCurrentUser(Guid userId) : ICurrentUser
    {
        public string? Name => "tester";
        public Guid GetUserId() => userId;
        public string? GetUserEmail() => "tester@buzmag.local";
        public string? GetTenant() => "tenant-test";
        public bool IsAuthenticated() => true;
        public bool IsInRole(string role) => false;
        public IEnumerable<Claim>? GetUserClaims() => [];
    }
}

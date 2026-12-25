using Asp.Versioning;
using FluentValidation;
using FSH.Framework.Persistence;
using FSH.Framework.Shared.Constants;
using FSH.Framework.Web.Modules;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Diagnostics.HealthChecks;
using Microsoft.Extensions.Hosting;
using Villsource.BuzMag.MasterData.Constants;
using Villsource.BuzMag.MasterData.Contracts.Authorization;
using Villsource.BuzMag.MasterData.Contracts.Documents;
using Villsource.BuzMag.MasterData.Contracts.Services;
using Villsource.BuzMag.MasterData.Data;
using Villsource.BuzMag.MasterData.Features.v1.Admin;
using Villsource.BuzMag.MasterData.Features.v1.Currencies.Endpoints;
using Villsource.BuzMag.MasterData.Features.v1.DocumentTypes.Endpoints;
using Villsource.BuzMag.MasterData.Features.v1.EnumOptions.Endpoints;
using Villsource.BuzMag.MasterData.Features.v1.ExchangeRates.Endpoints;
using Villsource.BuzMag.MasterData.Features.v1.Geography.Endpoints;
using Villsource.BuzMag.MasterData.Features.v1.Holidays.Endpoints;
using Villsource.BuzMag.MasterData.Features.v1.Languages.Endpoints;
using Villsource.BuzMag.MasterData.Features.v1.LookupOptions.Endpoints;
using Villsource.BuzMag.MasterData.Features.v1.NumberSequences.Endpoints;
using Villsource.BuzMag.MasterData.Features.v1.PaymentMethods.Endpoints;
using Villsource.BuzMag.MasterData.Features.v1.PaymentTerms.Endpoints;
using Villsource.BuzMag.MasterData.Features.v1.TaxCodes.Endpoints;
using Villsource.BuzMag.MasterData.Features.v1.TimeZones.Endpoints;
using Villsource.BuzMag.MasterData.Features.v1.UnitsOfMeasure.Endpoints;
using Villsource.BuzMag.MasterData.Services;

namespace Villsource.BuzMag.MasterData;

public sealed class MasterDataModule : IModule
{
    public void ConfigureServices(IHostApplicationBuilder builder)
    {
        ArgumentNullException.ThrowIfNull(builder);

        PermissionConstants.Register(MasterDataPermissions.All);

        builder.Services.AddHeroDbContext<MasterDataDbContext>();
        builder.Services.AddScoped<IDbInitializer, MasterDataDbInitializer>();

        builder.Services.AddScoped<INumberSequenceGeneratorService, NumberSequenceGeneratorService>();
        builder.Services.AddScoped<ICurrencyExchangeService, CurrencyExchangeService>();
        builder.Services.AddScoped<IUomConversionService, UomConversionService>();
        builder.Services.AddScoped<ITaxCalculationService, TaxCalculationService>();
        builder.Services.AddScoped<IPaymentTermCalculator, PaymentTermCalculator>();

        builder.Services.AddValidatorsFromAssembly(typeof(MasterDataModule).Assembly, ServiceLifetime.Singleton);

        builder.Services.AddSingleton<IDocumentTypeRegistry, DocumentTypeRegistry>();

        builder.Services.AddDocumentTypes(
            new DocumentTypeDefinition("QT", "Quotation", "Sales"),
            new DocumentTypeDefinition("SO", "Sales Order", "Sales"),
            new DocumentTypeDefinition("DO", "Delivery Order", "Sales"),
            new DocumentTypeDefinition("INV", "Invoice / Tax Invoice", "Finance"),
            new DocumentTypeDefinition("CN", "Credit Note", "Finance"),
            new DocumentTypeDefinition("DN", "Debit Note", "Finance"),
            new DocumentTypeDefinition("PR", "Purchase Requisition", "Procurement"),
            new DocumentTypeDefinition("PO", "Purchase Order", "Procurement"),
            new DocumentTypeDefinition("GR", "Goods Receipt", "Inventory"),
            new DocumentTypeDefinition("BILL", "Vendor Bill", "Finance"),
            new DocumentTypeDefinition("PV", "Payment Voucher", "Finance"),
            new DocumentTypeDefinition("RV", "Receipt Voucher", "Finance"),
            new DocumentTypeDefinition("JV", "Journal Voucher", "Finance")
        );

        builder.Services.AddHealthChecks().AddDbContextCheck<MasterDataDbContext>(
            name: "db:masterdata",
            failureStatus: HealthStatus.Unhealthy);
    }

    public void MapEndpoints(IEndpointRouteBuilder endpoints)
    {
        ArgumentNullException.ThrowIfNull(endpoints);

        var versionSet = endpoints.NewApiVersionSet()
            .HasApiVersion(new ApiVersion(1))
            .ReportApiVersions()
            .Build();

        var group = endpoints.MapGroup("api/v{version:apiVersion}/master-data")
            .WithTags(ApiTags.MasterData)
            .WithApiVersionSet(versionSet);

        group.MapMasterDataAdminEndpoints();
        group.MapCurrencyEndpoints();
        group.MapExchangeRateEndpoints();
        group.MapGeographyEndpoints();
        group.MapLanguageEndpoints();
        group.MapTimeZoneEndpoints();
        group.MapDocumentTypeEndpoints();
        group.MapUnitOfMeasureEndpoints();
        group.MapTaxCodeEndpoints();
        group.MapPaymentTermEndpoints();
        group.MapPaymentMethodEndpoints();
        group.MapNumberSequenceEndpoints();
        group.MapHolidayCalendarEndpoints();

        group.MapMasterDataEnumOptionEndpoints();
        group.MapMasterDataLookupOptionEndpoints();
    }
}

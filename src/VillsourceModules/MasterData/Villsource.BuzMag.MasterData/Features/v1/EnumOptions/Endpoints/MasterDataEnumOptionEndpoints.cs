using System.ComponentModel;
using Mediator;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using Villsource.BuzMag.MasterData.Contracts.v1.DocumentTypes;
using Villsource.BuzMag.MasterData.Contracts.v1.EnumOptions.Queries;
using Villsource.ObjectValue;

namespace Villsource.BuzMag.MasterData.Features.v1.EnumOptions.Endpoints;

public static class MasterDataEnumOptionEndpoints
{
    public static IEndpointRouteBuilder MapMasterDataEnumOptionEndpoints(this IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/enum")
            .RequireAuthorization()
            .ProducesProblem(StatusCodes.Status401Unauthorized)
            .ProducesProblem(StatusCodes.Status403Forbidden);

        group.MapGet("/exchange-rate-types", async ([Description("Optional case-insensitive keyword filter.")] string? keyword, ISender m, CancellationToken ct) => Results.Ok(await m.Send(new GetExchangeRateTypeEnumOptionsQuery(keyword), ct).ConfigureAwait(false)))
            .WithName("EnumExchangeRateTypes").WithSummary("Enum exchange rate types").WithDescription("Retrieves unified option items for ExchangeRateType SmartEnum values.")
            .Produces<IReadOnlyList<UnifiedOptionItemDto>>(StatusCodes.Status200OK, "application/json");
        group.MapGet("/uom-dimensions", async ([Description("Optional case-insensitive keyword filter.")] string? keyword, ISender m, CancellationToken ct) => Results.Ok(await m.Send(new GetUomDimensionEnumOptionsQuery(keyword), ct).ConfigureAwait(false)))
            .WithName("EnumUomDimensions").WithSummary("Enum UoM dimensions").WithDescription("Retrieves unified option items for UomDimension SmartEnum values including SI base symbol metadata.")
            .Produces<IReadOnlyList<UnifiedOptionItemDto>>(StatusCodes.Status200OK, "application/json");
        group.MapGet("/tax-types", async ([Description("Optional case-insensitive keyword filter.")] string? keyword, ISender m, CancellationToken ct) => Results.Ok(await m.Send(new GetTaxTypeEnumOptionsQuery(keyword), ct).ConfigureAwait(false)))
            .WithName("EnumTaxTypes").WithSummary("Enum tax types").WithDescription("Retrieves unified option items for TaxType SmartEnum values including withholding and inclusive flags.")
            .Produces<IReadOnlyList<UnifiedOptionItemDto>>(StatusCodes.Status200OK, "application/json");
        group.MapGet("/payment-method-categories", async ([Description("Optional case-insensitive keyword filter.")] string? keyword, ISender m, CancellationToken ct) => Results.Ok(await m.Send(new GetPaymentMethodCategoryEnumOptionsQuery(keyword), ct).ConfigureAwait(false)))
            .WithName("EnumPaymentMethodCategories").WithSummary("Enum payment method categories").WithDescription("Retrieves unified option items for PaymentMethodCategory SmartEnum values.")
            .Produces<IReadOnlyList<UnifiedOptionItemDto>>(StatusCodes.Status200OK, "application/json");
        group.MapGet("/region-types", async ([Description("Optional case-insensitive keyword filter.")] string? keyword, ISender m, CancellationToken ct) => Results.Ok(await m.Send(new GetRegionTypeEnumOptionsQuery(keyword), ct).ConfigureAwait(false)))
            .WithName("EnumRegionTypes").WithSummary("Enum region types").WithDescription("Retrieves unified option items for RegionType SmartEnum values.")
            .Produces<IReadOnlyList<UnifiedOptionItemDto>>(StatusCodes.Status200OK, "application/json");
        group.MapGet("/rounding-modes", async ([Description("Optional case-insensitive keyword filter.")] string? keyword, ISender m, CancellationToken ct) => Results.Ok(await m.Send(new GetRoundingModeEnumOptionsQuery(keyword), ct).ConfigureAwait(false)))
            .WithName("EnumRoundingModes").WithSummary("Enum rounding modes").WithDescription("Retrieves unified option items for RoundingMode SmartEnum values with midpoint rounding examples.")
            .Produces<IReadOnlyList<UnifiedOptionItemDto>>(StatusCodes.Status200OK, "application/json");
        group.MapGet("/sequence-reset-policies", async ([Description("Optional case-insensitive keyword filter.")] string? keyword, ISender m, CancellationToken ct) => Results.Ok(await m.Send(new GetSequenceResetPolicyEnumOptionsQuery(keyword), ct).ConfigureAwait(false)))
            .WithName("EnumSequenceResetPolicies").WithSummary("Enum sequence reset policies").WithDescription("Retrieves unified option items for all 8 SequenceResetPolicy loop types (NEVER, YEARLY, FISCAL_YEARLY, HALF_YEARLY, QUARTERLY, MONTHLY, WEEKLY, DAILY).")
            .Produces<IReadOnlyList<UnifiedOptionItemDto>>(StatusCodes.Status200OK, "application/json");
        group.MapGet("/sequence-overflow-policies", async ([Description("Optional case-insensitive keyword filter.")] string? keyword, ISender m, CancellationToken ct) => Results.Ok(await m.Send(new GetSequenceOverflowPolicyEnumOptionsQuery(keyword), ct).ConfigureAwait(false)))
            .WithName("EnumSequenceOverflowPolicies").WithSummary("Enum sequence overflow policies").WithDescription("Retrieves unified option items for SequenceOverflowPolicy values (EXPAND, THROW).")
            .Produces<IReadOnlyList<UnifiedOptionItemDto>>(StatusCodes.Status200OK, "application/json");
        group.MapGet("/sequence-template-tokens", async ([Description("Optional case-insensitive keyword filter.")] string? keyword, ISender m, CancellationToken ct) => Results.Ok(await m.Send(new GetSequenceTemplateTokenEnumOptionsQuery(keyword), ct).ConfigureAwait(false)))
            .WithName("EnumSequenceTemplateTokens").WithSummary("Enum sequence template tokens").WithDescription("Retrieves all supported dynamic format template tokens (Gregorian, Buddhist Era, Fiscal Calendar, ISO Week, Scope, Sequence) with sample outputs.")
            .Produces<IReadOnlyList<UnifiedOptionItemDto>>(StatusCodes.Status200OK, "application/json");
        group.MapGet("/document-types", async ([Description("Optional case-insensitive keyword filter.")] string? keyword, ISender m, CancellationToken ct) => Results.Ok(await m.Send(new GetMasterDataDocumentTypeEnumOptionsQuery(keyword), ct).ConfigureAwait(false)))
            .WithName("EnumDocumentTypes").WithSummary("Enum document types").WithDescription("Retrieves unified option items for registered IDocumentTypeRegistry entries.")
            .Produces<IReadOnlyList<UnifiedOptionItemDto>>(StatusCodes.Status200OK, "application/json");
        group.MapGet("/genders", async ([Description("Optional case-insensitive keyword filter.")] string? keyword, ISender m, CancellationToken ct) => Results.Ok(await m.Send(new GetGenderEnumOptionsQuery(keyword), ct).ConfigureAwait(false)))
            .WithName("EnumGenders").WithSummary("Enum genders").WithDescription("Retrieves unified option items for Gender SmartEnum values.")
            .Produces<IReadOnlyList<UnifiedOptionItemDto>>(StatusCodes.Status200OK, "application/json");
        group.MapGet("/identification-types", async ([Description("Optional case-insensitive keyword filter.")] string? keyword, ISender m, CancellationToken ct) => Results.Ok(await m.Send(new GetIdentificationTypeEnumOptionsQuery(keyword), ct).ConfigureAwait(false)))
            .WithName("EnumIdentificationTypes").WithSummary("Enum identification types").WithDescription("Retrieves unified option items for IdentificationType SmartEnum values.")
            .Produces<IReadOnlyList<UnifiedOptionItemDto>>(StatusCodes.Status200OK, "application/json");
        group.MapGet("/cost-center-function-types", async ([Description("Optional case-insensitive keyword filter.")] string? keyword, ISender m, CancellationToken ct) => Results.Ok(await m.Send(new GetCostCenterFunctionTypeEnumOptionsQuery(keyword), ct).ConfigureAwait(false)))
            .WithName("EnumCostCenterFunctionTypes").WithSummary("Enum cost center function types").WithDescription("Retrieves unified option items for CostCenterFunctionType SmartEnum values including IAS 1 / TFRS 1 financial statement mapping metadata.")
            .Produces<IReadOnlyList<UnifiedOptionItemDto>>(StatusCodes.Status200OK, "application/json");
        group.MapGet("/holiday-types", async ([Description("Optional case-insensitive keyword filter.")] string? keyword, ISender m, CancellationToken ct) => Results.Ok(await m.Send(new GetHolidayTypeEnumOptionsQuery(keyword), ct).ConfigureAwait(false)))
            .WithName("EnumHolidayTypes").WithSummary("Enum holiday types").WithDescription("Retrieves unified option items for HolidayType SmartEnum values.")
            .Produces<IReadOnlyList<UnifiedOptionItemDto>>(StatusCodes.Status200OK, "application/json");

        return app;
    }
}

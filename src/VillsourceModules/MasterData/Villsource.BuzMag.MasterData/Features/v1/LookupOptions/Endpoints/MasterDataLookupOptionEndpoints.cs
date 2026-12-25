using FSH.Framework.Shared.Persistence;
using Mediator;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using Villsource.BuzMag.MasterData.Contracts.v1.LookupOptions.Queries;
using Villsource.ObjectValue;

namespace Villsource.BuzMag.MasterData.Features.v1.LookupOptions.Endpoints;

public static class MasterDataLookupOptionEndpoints
{
    public static IEndpointRouteBuilder MapMasterDataLookupOptionEndpoints(this IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/lookup")
            .RequireAuthorization()
            .ProducesProblem(StatusCodes.Status401Unauthorized)
            .ProducesProblem(StatusCodes.Status403Forbidden);

        group.MapGet("/currencies", async ([AsParameters] GetCurrencyLookupOptionsQuery q, ISender m, CancellationToken ct) => Results.Ok(await m.Send(q, ct).ConfigureAwait(false)))
            .WithName("LookupCurrencies").WithSummary("Lookup currencies").WithDescription("Retrieves paginated unified option items for currencies keyed by ISO 4217 code.")
            .Produces<PagedResponse<UnifiedOptionItemDto>>(StatusCodes.Status200OK, "application/json").ProducesValidationProblem(StatusCodes.Status400BadRequest);
        group.MapGet("/countries", async ([AsParameters] GetCountryLookupOptionsQuery q, ISender m, CancellationToken ct) => Results.Ok(await m.Send(q, ct).ConfigureAwait(false)))
            .WithName("LookupCountries").WithSummary("Lookup countries").WithDescription("Retrieves paginated unified option items for ISO 3166-1 countries keyed by Alpha-2 code.")
            .Produces<PagedResponse<UnifiedOptionItemDto>>(StatusCodes.Status200OK, "application/json").ProducesValidationProblem(StatusCodes.Status400BadRequest);
        group.MapGet("/regions", async ([AsParameters] GetRegionLookupOptionsQuery q, ISender m, CancellationToken ct) => Results.Ok(await m.Send(q, ct).ConfigureAwait(false)))
            .WithName("LookupRegions").WithSummary("Lookup regions").WithDescription("Retrieves paginated unified option items for regions/provinces keyed by region code.")
            .Produces<PagedResponse<UnifiedOptionItemDto>>(StatusCodes.Status200OK, "application/json").ProducesValidationProblem(StatusCodes.Status400BadRequest);
        group.MapGet("/languages", async ([AsParameters] GetLanguageLookupOptionsQuery q, ISender m, CancellationToken ct) => Results.Ok(await m.Send(q, ct).ConfigureAwait(false)))
            .WithName("LookupLanguages").WithSummary("Lookup languages").WithDescription("Retrieves paginated unified option items for global ISO 639-1 languages keyed by language code.")
            .Produces<PagedResponse<UnifiedOptionItemDto>>(StatusCodes.Status200OK, "application/json").ProducesValidationProblem(StatusCodes.Status400BadRequest);
        group.MapGet("/time-zones", async ([AsParameters] GetTimeZoneLookupOptionsQuery q, ISender m, CancellationToken ct) => Results.Ok(await m.Send(q, ct).ConfigureAwait(false)))
            .WithName("LookupTimeZones").WithSummary("Lookup time zones").WithDescription("Retrieves paginated unified option items for canonical IANA time zones keyed by IANA ID.")
            .Produces<PagedResponse<UnifiedOptionItemDto>>(StatusCodes.Status200OK, "application/json").ProducesValidationProblem(StatusCodes.Status400BadRequest);
        group.MapGet("/units-of-measure", async ([AsParameters] GetUnitOfMeasureLookupOptionsQuery q, ISender m, CancellationToken ct) => Results.Ok(await m.Send(q, ct).ConfigureAwait(false)))
            .WithName("LookupUnitsOfMeasure").WithSummary("Lookup units of measure").WithDescription("Retrieves paginated unified option items for units of measure keyed by UoM code.")
            .Produces<PagedResponse<UnifiedOptionItemDto>>(StatusCodes.Status200OK, "application/json").ProducesValidationProblem(StatusCodes.Status400BadRequest);
        group.MapGet("/tax-codes", async ([AsParameters] GetTaxCodeLookupOptionsQuery q, ISender m, CancellationToken ct) => Results.Ok(await m.Send(q, ct).ConfigureAwait(false)))
            .WithName("LookupTaxCodes").WithSummary("Lookup tax codes").WithDescription("Retrieves paginated unified option items for tax codes keyed by tax code.")
            .Produces<PagedResponse<UnifiedOptionItemDto>>(StatusCodes.Status200OK, "application/json").ProducesValidationProblem(StatusCodes.Status400BadRequest);
        group.MapGet("/payment-terms", async ([AsParameters] GetPaymentTermLookupOptionsQuery q, ISender m, CancellationToken ct) => Results.Ok(await m.Send(q, ct).ConfigureAwait(false)))
            .WithName("LookupPaymentTerms").WithSummary("Lookup payment terms").WithDescription("Retrieves paginated unified option items for payment terms keyed by payment term code.")
            .Produces<PagedResponse<UnifiedOptionItemDto>>(StatusCodes.Status200OK, "application/json").ProducesValidationProblem(StatusCodes.Status400BadRequest);
        group.MapGet("/payment-methods", async ([AsParameters] GetPaymentMethodLookupOptionsQuery q, ISender m, CancellationToken ct) => Results.Ok(await m.Send(q, ct).ConfigureAwait(false)))
            .WithName("LookupPaymentMethods").WithSummary("Lookup payment methods").WithDescription("Retrieves paginated unified option items for payment methods keyed by payment method code.")
            .Produces<PagedResponse<UnifiedOptionItemDto>>(StatusCodes.Status200OK, "application/json").ProducesValidationProblem(StatusCodes.Status400BadRequest);
        group.MapGet("/number-sequences", async ([AsParameters] GetNumberSequenceLookupOptionsQuery q, ISender m, CancellationToken ct) => Results.Ok(await m.Send(q, ct).ConfigureAwait(false)))
            .WithName("LookupNumberSequences").WithSummary("Lookup number sequences").WithDescription("Retrieves paginated unified option items for document number sequence rules keyed by rule code.")
            .Produces<PagedResponse<UnifiedOptionItemDto>>(StatusCodes.Status200OK, "application/json").ProducesValidationProblem(StatusCodes.Status400BadRequest);
        group.MapGet("/document-types", async ([AsParameters] GetMasterDataDocumentTypeLookupOptionsQuery q, ISender m, CancellationToken ct) => Results.Ok(await m.Send(q, ct).ConfigureAwait(false)))
            .WithName("LookupMasterDataDocumentTypes").WithSummary("Lookup document types").WithDescription("Retrieves paginated unified option items for registered document types enriched with active sequence rule counts and default coverage.")
            .Produces<PagedResponse<UnifiedOptionItemDto>>(StatusCodes.Status200OK, "application/json").ProducesValidationProblem(StatusCodes.Status400BadRequest);
        group.MapGet("/holiday-calendars", async ([AsParameters] GetHolidayCalendarLookupOptionsQuery q, ISender m, CancellationToken ct) => Results.Ok(await m.Send(q, ct).ConfigureAwait(false)))
            .WithName("LookupHolidayCalendars").WithSummary("Lookup holiday calendars").WithDescription("Retrieves paginated unified option items for holiday calendars keyed by reference ID (refId).")
            .Produces<PagedResponse<UnifiedOptionItemDto>>(StatusCodes.Status200OK, "application/json").ProducesValidationProblem(StatusCodes.Status400BadRequest);

        return app;
    }
}

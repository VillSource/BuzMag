using System.ComponentModel;
using FSH.Framework.Shared.Identity.Authorization;
using FSH.Framework.Shared.Persistence;
using FSH.Framework.Web.Idempotency;
using Mediator;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Routing;
using Villsource.BuzMag.MasterData.Contracts.Authorization;
using Villsource.BuzMag.MasterData.Contracts.Dtos.PaymentTerms;
using Villsource.BuzMag.MasterData.Contracts.v1.PaymentTerms;

namespace Villsource.BuzMag.MasterData.Features.v1.PaymentTerms.Endpoints;

public sealed record UpdatePaymentTermRequest(
    string Name,
    string InternationalName,
    int NetDays = 0,
    bool EndOfMonth = false,
    int? CutoffDayOfMonth = null,
    decimal DiscountPercent = 0m,
    int DiscountDays = 0,
    bool IsCashOnDelivery = false,
    int SortOrder = 0);

public static class PaymentTermEndpoints
{
    public static IEndpointRouteBuilder MapPaymentTermEndpoints(this IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/payment-terms").RequireAuthorization()
            .ProducesProblem(StatusCodes.Status401Unauthorized).ProducesProblem(StatusCodes.Status403Forbidden);

        group.MapGet("/", async ([AsParameters] SearchPaymentTermsQuery q, ISender m, CancellationToken ct) => Results.Ok(await m.Send(q, ct).ConfigureAwait(false)))
            .RequirePermission(MasterDataPermissions.PaymentTerms.View).WithName("SearchPaymentTerms")
            .WithSummary("Search payment terms").WithDescription("Searches and paginates payment terms with optional COD, keyword, and active status filters.")
            .Produces<PagedResponse<PaymentTermDto>>(StatusCodes.Status200OK, "application/json").ProducesValidationProblem(StatusCodes.Status400BadRequest);
        group.MapPost("/calculate-schedule", async ([FromBody] CalculatePaymentTermScheduleQuery q, ISender m, CancellationToken ct) => Results.Ok(await m.Send(q, ct).ConfigureAwait(false)))
            .RequirePermission(MasterDataPermissions.PaymentTerms.View).WithName("CalculatePaymentTermSchedule")
            .WithSummary("Calculate payment due schedule").WithDescription("Computes due date, early payment discount deadline, and discounted amount for a given document date and optional amount.")
            .Accepts<CalculatePaymentTermScheduleQuery>("application/json").Produces<PaymentTermScheduleDto>(StatusCodes.Status200OK, "application/json").ProducesValidationProblem(StatusCodes.Status400BadRequest).ProducesProblem(StatusCodes.Status404NotFound);
        group.MapGet("/{code}", async ([Description("Unique code of the payment term (e.g. NET30, COD).")] string code, ISender m, CancellationToken ct) => Results.Ok(await m.Send(new GetPaymentTermByCodeQuery(code), ct).ConfigureAwait(false)))
            .RequirePermission(MasterDataPermissions.PaymentTerms.View).WithName("GetPaymentTerm")
            .WithSummary("Get payment term by code").WithDescription("Retrieves payment term configuration including net days, EOM rule, cutoff day, and early discount terms.")
            .Produces<PaymentTermDto>(StatusCodes.Status200OK, "application/json").ProducesProblem(StatusCodes.Status404NotFound);
        group.MapPost("/", async ([FromBody] CreatePaymentTermCommand cmd, ISender m, CancellationToken ct) => { var code = await m.Send(cmd, ct).ConfigureAwait(false); return Results.CreatedAtRoute("GetPaymentTerm", new { code }, code); })
            .RequirePermission(MasterDataPermissions.PaymentTerms.Create).WithIdempotency().WithName("CreatePaymentTerm")
            .WithSummary("Create a payment term").WithDescription("Creates a new tenant payment term and returns its code.")
            .Accepts<CreatePaymentTermCommand>("application/json").Produces<string>(StatusCodes.Status201Created, "application/json").ProducesValidationProblem(StatusCodes.Status400BadRequest).ProducesProblem(StatusCodes.Status409Conflict);
        group.MapPut("/{code}", async ([Description("Unique code of the payment term.")] string code, [FromBody] UpdatePaymentTermRequest request, ISender m, CancellationToken ct) => Results.Ok(await m.Send(new UpdatePaymentTermCommand(code, request.Name, request.InternationalName, request.NetDays, request.EndOfMonth, request.CutoffDayOfMonth, request.DiscountPercent, request.DiscountDays, request.IsCashOnDelivery, request.SortOrder), ct).ConfigureAwait(false)))
            .RequirePermission(MasterDataPermissions.PaymentTerms.Update).WithName("UpdatePaymentTerm")
            .WithSummary("Update a payment term").WithDescription("Updates localized names, net days, end-of-month cutoff rules, and discount settings.")
            .Accepts<UpdatePaymentTermRequest>("application/json").Produces<string>(StatusCodes.Status200OK, "application/json").ProducesValidationProblem(StatusCodes.Status400BadRequest).ProducesProblem(StatusCodes.Status404NotFound);
        group.MapPatch("/{code}/set-default", async ([Description("Unique code of the payment term.")] string code, ISender m, CancellationToken ct) => Results.Ok(await m.Send(new SetDefaultPaymentTermCommand(code), ct).ConfigureAwait(false)))
            .RequirePermission(MasterDataPermissions.PaymentTerms.Update).WithName("SetDefaultPaymentTerm")
            .WithSummary("Set default payment term").WithDescription("Marks the specified active payment term as the tenant default.").Produces<string>(StatusCodes.Status200OK, "application/json").ProducesProblem(StatusCodes.Status404NotFound).ProducesProblem(StatusCodes.Status400BadRequest);
        group.MapPatch("/{code}/activate", async ([Description("Unique code of the payment term.")] string code, ISender m, CancellationToken ct) => Results.Ok(await m.Send(new ActivatePaymentTermCommand(code), ct).ConfigureAwait(false)))
            .RequirePermission(MasterDataPermissions.PaymentTerms.Activate).WithName("ActivatePaymentTerm")
            .WithSummary("Activate a payment term").WithDescription("Activates an inactive payment term.").Produces<string>(StatusCodes.Status200OK, "application/json").ProducesProblem(StatusCodes.Status404NotFound);
        group.MapPatch("/{code}/deactivate", async ([Description("Unique code of the payment term.")] string code, ISender m, CancellationToken ct) => Results.Ok(await m.Send(new DeactivatePaymentTermCommand(code), ct).ConfigureAwait(false)))
            .RequirePermission(MasterDataPermissions.PaymentTerms.Activate).WithName("DeactivatePaymentTerm")
            .WithSummary("Deactivate a payment term").WithDescription("Deactivates a non-default payment term.").Produces<string>(StatusCodes.Status200OK, "application/json").ProducesProblem(StatusCodes.Status404NotFound).ProducesProblem(StatusCodes.Status400BadRequest);
        group.MapDelete("/{code}", async ([Description("Unique code of the payment term.")] string code, ISender m, CancellationToken ct) => Results.Ok(await m.Send(new DeletePaymentTermCommand(code), ct).ConfigureAwait(false)))
            .RequirePermission(MasterDataPermissions.PaymentTerms.Delete).WithName("DeletePaymentTerm")
            .WithSummary("Soft-delete a custom payment term").WithDescription("Soft-deletes a non-system-seeded, non-default payment term.").Produces<string>(StatusCodes.Status200OK, "application/json").ProducesProblem(StatusCodes.Status404NotFound).ProducesProblem(StatusCodes.Status400BadRequest);

        return app;
    }
}

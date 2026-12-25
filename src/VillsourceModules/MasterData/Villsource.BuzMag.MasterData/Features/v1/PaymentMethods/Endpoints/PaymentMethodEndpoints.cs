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
using Villsource.BuzMag.MasterData.Contracts.Dtos.PaymentMethods;
using Villsource.BuzMag.MasterData.Contracts.v1.PaymentMethods;

namespace Villsource.BuzMag.MasterData.Features.v1.PaymentMethods.Endpoints;

public sealed record UpdatePaymentMethodRequest(
    string Name,
    string InternationalName,
    string Category,
    bool RequiresBankAccount = false,
    bool RequiresReferenceNumber = false,
    bool RequiresChequeDate = false,
    decimal SurchargePercent = 0m,
    int SortOrder = 0);

public static class PaymentMethodEndpoints
{
    public static IEndpointRouteBuilder MapPaymentMethodEndpoints(this IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/payment-methods").RequireAuthorization()
            .ProducesProblem(StatusCodes.Status401Unauthorized).ProducesProblem(StatusCodes.Status403Forbidden);

        group.MapGet("/", async ([AsParameters] SearchPaymentMethodsQuery q, ISender m, CancellationToken ct) => Results.Ok(await m.Send(q, ct).ConfigureAwait(false)))
            .RequirePermission(MasterDataPermissions.PaymentMethods.View).WithName("SearchPaymentMethods")
            .WithSummary("Search payment methods").WithDescription("Searches and paginates settlement payment methods with optional category, bank-account requirement, keyword, and active status filters.")
            .Produces<PagedResponse<PaymentMethodDto>>(StatusCodes.Status200OK, "application/json").ProducesValidationProblem(StatusCodes.Status400BadRequest);
        group.MapGet("/{code}", async ([Description("Unique code of the payment method (e.g. CASH, BANK_TRANSFER).")] string code, ISender m, CancellationToken ct) => Results.Ok(await m.Send(new GetPaymentMethodByCodeQuery(code), ct).ConfigureAwait(false)))
            .RequirePermission(MasterDataPermissions.PaymentMethods.View).WithName("GetPaymentMethod")
            .WithSummary("Get payment method by code").WithDescription("Retrieves payment method metadata including required validation flags and surcharge percentage.")
            .Produces<PaymentMethodDto>(StatusCodes.Status200OK, "application/json").ProducesProblem(StatusCodes.Status404NotFound);
        group.MapPost("/", async ([FromBody] CreatePaymentMethodCommand cmd, ISender m, CancellationToken ct) => { var code = await m.Send(cmd, ct).ConfigureAwait(false); return Results.CreatedAtRoute("GetPaymentMethod", new { code }, code); })
            .RequirePermission(MasterDataPermissions.PaymentMethods.Create).WithIdempotency().WithName("CreatePaymentMethod")
            .WithSummary("Create a payment method").WithDescription("Creates a new tenant payment method and returns its code.")
            .Accepts<CreatePaymentMethodCommand>("application/json").Produces<string>(StatusCodes.Status201Created, "application/json").ProducesValidationProblem(StatusCodes.Status400BadRequest).ProducesProblem(StatusCodes.Status409Conflict);
        group.MapPut("/{code}", async ([Description("Unique code of the payment method.")] string code, [FromBody] UpdatePaymentMethodRequest request, ISender m, CancellationToken ct) => Results.Ok(await m.Send(new UpdatePaymentMethodCommand(code, request.Name, request.InternationalName, request.Category, request.RequiresBankAccount, request.RequiresReferenceNumber, request.RequiresChequeDate, request.SurchargePercent, request.SortOrder), ct).ConfigureAwait(false)))
            .RequirePermission(MasterDataPermissions.PaymentMethods.Update).WithName("UpdatePaymentMethod")
            .WithSummary("Update a payment method").WithDescription("Updates localized names, category, required validation flags, and surcharge percentage.")
            .Accepts<UpdatePaymentMethodRequest>("application/json").Produces<string>(StatusCodes.Status200OK, "application/json").ProducesValidationProblem(StatusCodes.Status400BadRequest).ProducesProblem(StatusCodes.Status404NotFound);
        group.MapPatch("/{code}/set-default", async ([Description("Unique code of the payment method.")] string code, ISender m, CancellationToken ct) => Results.Ok(await m.Send(new SetDefaultPaymentMethodCommand(code), ct).ConfigureAwait(false)))
            .RequirePermission(MasterDataPermissions.PaymentMethods.Update).WithName("SetDefaultPaymentMethod")
            .WithSummary("Set default payment method").WithDescription("Marks the specified active payment method as the tenant default.").Produces<string>(StatusCodes.Status200OK, "application/json").ProducesProblem(StatusCodes.Status404NotFound).ProducesProblem(StatusCodes.Status400BadRequest);
        group.MapPatch("/{code}/activate", async ([Description("Unique code of the payment method.")] string code, ISender m, CancellationToken ct) => Results.Ok(await m.Send(new ActivatePaymentMethodCommand(code), ct).ConfigureAwait(false)))
            .RequirePermission(MasterDataPermissions.PaymentMethods.Activate).WithName("ActivatePaymentMethod")
            .WithSummary("Activate a payment method").WithDescription("Activates an inactive payment method.").Produces<string>(StatusCodes.Status200OK, "application/json").ProducesProblem(StatusCodes.Status404NotFound);
        group.MapPatch("/{code}/deactivate", async ([Description("Unique code of the payment method.")] string code, ISender m, CancellationToken ct) => Results.Ok(await m.Send(new DeactivatePaymentMethodCommand(code), ct).ConfigureAwait(false)))
            .RequirePermission(MasterDataPermissions.PaymentMethods.Activate).WithName("DeactivatePaymentMethod")
            .WithSummary("Deactivate a payment method").WithDescription("Deactivates a non-default payment method.").Produces<string>(StatusCodes.Status200OK, "application/json").ProducesProblem(StatusCodes.Status404NotFound).ProducesProblem(StatusCodes.Status400BadRequest);
        group.MapDelete("/{code}", async ([Description("Unique code of the payment method.")] string code, ISender m, CancellationToken ct) => Results.Ok(await m.Send(new DeletePaymentMethodCommand(code), ct).ConfigureAwait(false)))
            .RequirePermission(MasterDataPermissions.PaymentMethods.Delete).WithName("DeletePaymentMethod")
            .WithSummary("Soft-delete a custom payment method").WithDescription("Soft-deletes a non-system-seeded, non-default payment method.").Produces<string>(StatusCodes.Status200OK, "application/json").ProducesProblem(StatusCodes.Status404NotFound).ProducesProblem(StatusCodes.Status400BadRequest);

        return app;
    }
}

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
using Villsource.BuzMag.MasterData.Contracts.Dtos.NumberSequences;
using Villsource.BuzMag.MasterData.Contracts.v1.NumberSequences;

namespace Villsource.BuzMag.MasterData.Features.v1.NumberSequences.Endpoints;

public sealed record UpdateNumberSequenceRuleRequest(
    string Name,
    string InternationalName,
    string FormatTemplate,
    string ResetPolicy,
    string? LegalEntityRefId = null,
    string? LegalEntityCode = null,
    string? ScopeCode = null,
    string? Prefix = null,
    string? Suffix = null,
    int FiscalYearStartMonth = 1,
    bool UseFiscalCalendarForSubPeriods = false,
    int ResetDayOfWeek = 1,
    string TimeZoneId = "Asia/Bangkok",
    long StartNumber = 1,
    int IncrementBy = 1,
    int PaddingLength = 4,
    string PaddingChar = "0",
    long? MaxNumber = null,
    string OverflowPolicy = "EXPAND",
    bool SeparateCounterPerScope = true,
    bool AllowBackdatedGeneration = true,
    bool IsDefaultForDocumentType = false,
    DateTimeOffset? ValidFrom = null,
    DateTimeOffset? ValidTo = null);

public sealed record SeedNumberSequenceCounterRequest(
    string ScopeBucketKey,
    string PeriodBucketKey,
    long LastValue);

public static class NumberSequenceEndpoints
{
    public static IEndpointRouteBuilder MapNumberSequenceEndpoints(this IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/number-sequences").RequireAuthorization()
            .ProducesProblem(StatusCodes.Status401Unauthorized).ProducesProblem(StatusCodes.Status403Forbidden);

        group.MapGet("/", async ([AsParameters] SearchNumberSequenceRulesQuery q, ISender m, CancellationToken ct) => Results.Ok(await m.Send(q, ct).ConfigureAwait(false)))
            .RequirePermission(MasterDataPermissions.NumberSequences.View).WithName("SearchNumberSequenceRules")
            .WithSummary("Search number sequence rules").WithDescription("Searches and paginates tenant-configurable document numbering rules by document type, legal entity, scope, reset policy, keyword, and active status.")
            .Produces<PagedResponse<NumberSequenceRuleDto>>(StatusCodes.Status200OK, "application/json").ProducesValidationProblem(StatusCodes.Status400BadRequest);

        group.MapPost("/preview", async ([FromBody] PreviewNumberSequenceQuery q, ISender m, CancellationToken ct) => Results.Ok(await m.Send(q, ct).ConfigureAwait(false)))
            .RequirePermission(MasterDataPermissions.NumberSequences.View).WithName("PreviewNumberSequence")
            .WithSummary("Preview formatted document number").WithDescription("Performs a dry-run preview of a saved rule or draft format template (including period/scope bucket keys) without mutating any running counter.")
            .Accepts<PreviewNumberSequenceQuery>("application/json").Produces<NumberSequencePreviewDto>(StatusCodes.Status200OK, "application/json").ProducesValidationProblem(StatusCodes.Status400BadRequest).ProducesProblem(StatusCodes.Status404NotFound);

        group.MapPost("/generate", async ([FromBody] GenerateDocumentNumberCommand cmd, ISender m, CancellationToken ct) => Results.Ok(await m.Send(cmd, ct).ConfigureAwait(false)))
            .RequirePermission(MasterDataPermissions.NumberSequences.Generate).WithIdempotency().WithName("GenerateDocumentNumber")
            .WithSummary("Generate next document number").WithDescription("Atomically resolves the highest-specificity matching rule and allocates the next formatted document number inside the appropriate scope and period bucket.")
            .Accepts<GenerateDocumentNumberCommand>("application/json").Produces<GeneratedDocumentNumberDto>(StatusCodes.Status200OK, "application/json").ProducesValidationProblem(StatusCodes.Status400BadRequest).ProducesProblem(StatusCodes.Status404NotFound).ProducesProblem(StatusCodes.Status409Conflict);

        group.MapPost("/generate-batch", async ([FromBody] GenerateDocumentNumberBatchCommand cmd, ISender m, CancellationToken ct) => Results.Ok(await m.Send(cmd, ct).ConfigureAwait(false)))
            .RequirePermission(MasterDataPermissions.NumberSequences.Generate).WithIdempotency().WithName("GenerateDocumentNumberBatch")
            .WithSummary("Generate batch of document numbers").WithDescription("Atomically reserves 1..1000 contiguous formatted document numbers in a single counter increment.")
            .Accepts<GenerateDocumentNumberBatchCommand>("application/json").Produces<IReadOnlyList<GeneratedDocumentNumberDto>>(StatusCodes.Status200OK, "application/json").ProducesValidationProblem(StatusCodes.Status400BadRequest).ProducesProblem(StatusCodes.Status404NotFound).ProducesProblem(StatusCodes.Status409Conflict);

        group.MapGet("/{code}", async ([Description("Unique code of the number sequence rule (e.g. INV-STD, PO-STD).")] string code, ISender m, CancellationToken ct) => Results.Ok(await m.Send(new GetNumberSequenceRuleByCodeQuery(code), ct).ConfigureAwait(false)))
            .RequirePermission(MasterDataPermissions.NumberSequences.View).WithName("GetNumberSequenceRule")
            .WithSummary("Get number sequence rule by code").WithDescription("Retrieves full configuration details of a document number sequence rule.")
            .Produces<NumberSequenceRuleDto>(StatusCodes.Status200OK, "application/json").ProducesProblem(StatusCodes.Status404NotFound);

        group.MapGet("/{code}/counters", async ([Description("Unique code of the number sequence rule.")] string code, ISender m, CancellationToken ct) => Results.Ok(await m.Send(new GetNumberSequenceCountersQuery(code), ct).ConfigureAwait(false)))
            .RequirePermission(MasterDataPermissions.NumberSequences.ManageCounters).WithName("GetNumberSequenceCounters")
            .WithSummary("List running counters for a rule").WithDescription("Lists all active scope/period counter buckets and their latest allocated numbers for the specified sequence rule.")
            .Produces<IReadOnlyList<NumberSequenceCounterDto>>(StatusCodes.Status200OK, "application/json").ProducesProblem(StatusCodes.Status404NotFound);

        group.MapPut("/{code}/counters/seed", async ([Description("Unique code of the number sequence rule.")] string code, [FromBody] SeedNumberSequenceCounterRequest request, ISender m, CancellationToken ct) => Results.Ok(await m.Send(new SeedNumberSequenceCounterCommand(code, request.ScopeBucketKey, request.PeriodBucketKey, request.LastValue), ct).ConfigureAwait(false)))
            .RequirePermission(MasterDataPermissions.NumberSequences.ManageCounters).WithName("SeedNumberSequenceCounter")
            .WithSummary("Seed or override a running counter").WithDescription("Sets the current LastValue for a specific scope/period bucket to continue numbering from a legacy system.")
            .Accepts<SeedNumberSequenceCounterRequest>("application/json").Produces<NumberSequenceCounterDto>(StatusCodes.Status200OK, "application/json").ProducesValidationProblem(StatusCodes.Status400BadRequest).ProducesProblem(StatusCodes.Status404NotFound);

        group.MapPost("/", async ([FromBody] CreateNumberSequenceRuleCommand cmd, ISender m, CancellationToken ct) => { var code = await m.Send(cmd, ct).ConfigureAwait(false); return Results.CreatedAtRoute("GetNumberSequenceRule", new { code }, code); })
            .RequirePermission(MasterDataPermissions.NumberSequences.Create).WithIdempotency().WithName("CreateNumberSequenceRule")
            .WithSummary("Create a number sequence rule").WithDescription("Creates a configurable document numbering rule with dynamic template tokens, reset loop, timezone, and fiscal calendar settings.")
            .Accepts<CreateNumberSequenceRuleCommand>("application/json").Produces<string>(StatusCodes.Status201Created, "application/json").ProducesValidationProblem(StatusCodes.Status400BadRequest).ProducesProblem(StatusCodes.Status409Conflict);

        group.MapPut("/{code}", async ([Description("Unique code of the number sequence rule.")] string code, [FromBody] UpdateNumberSequenceRuleRequest request, ISender m, CancellationToken ct) => Results.Ok(await m.Send(new UpdateNumberSequenceRuleCommand(code, request.Name, request.InternationalName, request.FormatTemplate, request.ResetPolicy, request.LegalEntityRefId, request.LegalEntityCode, request.ScopeCode, request.Prefix, request.Suffix, request.FiscalYearStartMonth, request.UseFiscalCalendarForSubPeriods, request.ResetDayOfWeek, request.TimeZoneId, request.StartNumber, request.IncrementBy, request.PaddingLength, request.PaddingChar, request.MaxNumber, request.OverflowPolicy, request.SeparateCounterPerScope, request.AllowBackdatedGeneration, request.IsDefaultForDocumentType, request.ValidFrom, request.ValidTo), ct).ConfigureAwait(false)))
            .RequirePermission(MasterDataPermissions.NumberSequences.Update).WithName("UpdateNumberSequenceRule")
            .WithSummary("Update a number sequence rule").WithDescription("Updates template, reset policy, fiscal offset, timezone, padding, scope, and validity settings on an existing rule.")
            .Accepts<UpdateNumberSequenceRuleRequest>("application/json").Produces<string>(StatusCodes.Status200OK, "application/json").ProducesValidationProblem(StatusCodes.Status400BadRequest).ProducesProblem(StatusCodes.Status404NotFound);

        group.MapPatch("/{code}/activate", async ([Description("Unique code of the number sequence rule.")] string code, ISender m, CancellationToken ct) => Results.Ok(await m.Send(new ActivateNumberSequenceRuleCommand(code), ct).ConfigureAwait(false)))
            .RequirePermission(MasterDataPermissions.NumberSequences.Activate).WithName("ActivateNumberSequenceRule")
            .WithSummary("Activate a number sequence rule").WithDescription("Activates an inactive number sequence rule.").Produces<string>(StatusCodes.Status200OK, "application/json").ProducesProblem(StatusCodes.Status404NotFound);

        group.MapPatch("/{code}/deactivate", async ([Description("Unique code of the number sequence rule.")] string code, ISender m, CancellationToken ct) => Results.Ok(await m.Send(new DeactivateNumberSequenceRuleCommand(code), ct).ConfigureAwait(false)))
            .RequirePermission(MasterDataPermissions.NumberSequences.Activate).WithName("DeactivateNumberSequenceRule")
            .WithSummary("Deactivate a number sequence rule").WithDescription("Deactivates an active number sequence rule.").Produces<string>(StatusCodes.Status200OK, "application/json").ProducesProblem(StatusCodes.Status404NotFound);

        group.MapDelete("/{code}", async ([Description("Unique code of the number sequence rule.")] string code, ISender m, CancellationToken ct) => Results.Ok(await m.Send(new DeleteNumberSequenceRuleCommand(code), ct).ConfigureAwait(false)))
            .RequirePermission(MasterDataPermissions.NumberSequences.Delete).WithName("DeleteNumberSequenceRule")
            .WithSummary("Soft-delete a custom number sequence rule").WithDescription("Soft-deletes a non-system-seeded number sequence rule.").Produces<string>(StatusCodes.Status200OK, "application/json").ProducesProblem(StatusCodes.Status404NotFound).ProducesProblem(StatusCodes.Status400BadRequest);

        return app;
    }
}

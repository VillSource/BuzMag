using FSH.Framework.Shared.Persistence;
using Mediator;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Routing;
using System.ComponentModel;
using Villsource.Modules.CoreAi.Contracts.v1.ModelConfigs;
using Villsource.Modules.CoreAi.Contracts.v1.ModelConfigs.Commands;
using Villsource.Modules.CoreAi.Contracts.v1.ModelConfigs.Queries;

namespace Villsource.Modules.CoreAi.Features.v1.ModelConfigs.Endpoints;

public static class ModelConfigEndpoints
{
    public static IEndpointRouteBuilder MapModelConfigEndpoints(this IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/providers")
            .WithTags("Ai Model Configs")
            .RequireAuthorization()
            .ProducesProblem(StatusCodes.Status401Unauthorized)
            .ProducesProblem(StatusCodes.Status403Forbidden);

        group.MapGet("/", async (
                [AsParameters] SearchProvidersQuery query,
                ISender mediator,
                CancellationToken cancellationToken) =>
            {
                var result = await mediator.Send(request: query, cancellationToken: cancellationToken);
                return Results.Ok(result);
            })
            .WithName("SearchProviders")
            .WithSummary("Search AI providers")
            .WithDescription("Searches and paginates AI providers with optional filters and sorting.")
            .Produces<PagedResponse<ProviderSummaryDto>>(StatusCodes.Status200OK, "application/json")
            .ProducesValidationProblem(StatusCodes.Status400BadRequest);

        group.MapGet("/{refId}", async (
                [Description("Unique reference ID of the provider.")] string refId,
                ISender mediator,
                CancellationToken cancellationToken) =>
            {
                var result = await mediator.Send(
                    request:           new GetProviderByRefIdQuery(RefId: refId),
                    cancellationToken: cancellationToken);
                return Results.Ok(result);
            })
            .WithName("GetProvider")
            .WithSummary("Get AI provider by reference ID")
            .WithDescription("Retrieves detailed provider configuration including active models.")
            .Produces<ProviderDetailDto>(StatusCodes.Status200OK, "application/json")
            .ProducesProblem(StatusCodes.Status404NotFound);

        group.MapPost("/", async (
                [FromBody] CreateProviderCommand command,
                ISender mediator,
                CancellationToken cancellationToken) =>
            {
                var refId = await mediator.Send(request: command, cancellationToken: cancellationToken);
                return Results.CreatedAtRoute(
                    routeName:   "GetProvider",
                    routeValues: new { refId },
                    value:       refId);
            })
            .WithName("CreateProvider")
            .WithSummary("Create an AI provider")
            .WithDescription("Creates a new AI provider with encrypted BYOK API key and returns its reference ID.")
            .Accepts<CreateProviderCommand>("application/json")
            .Produces<string>(StatusCodes.Status201Created, "application/json")
            .ProducesValidationProblem(StatusCodes.Status400BadRequest);

        group.MapPut("/{refId}", async (
                [Description("Unique reference ID of the provider.")] string refId,
                [FromBody] UpdateProviderRequest request,
                ISender mediator,
                CancellationToken cancellationToken) =>
            {
                var command      = Mappers.ModelConfigRequestMapper.ToCommand(request, refId: refId);
                var updatedRefId = await mediator.Send(request: command, cancellationToken: cancellationToken);
                return Results.Ok(updatedRefId);
            })
            .WithName("UpdateProvider")
            .WithSummary("Update an AI provider")
            .WithDescription("Updates provider metadata such as name and base URL.")
            .Accepts<UpdateProviderRequest>("application/json")
            .Produces<string>(StatusCodes.Status200OK, "application/json")
            .ProducesValidationProblem(StatusCodes.Status400BadRequest)
            .ProducesProblem(StatusCodes.Status404NotFound);

        group.MapPatch("/{refId}/api-key", async (
                [Description("Unique reference ID of the provider.")] string refId,
                [FromBody] RotateProviderApiKeyRequest request,
                ISender mediator,
                CancellationToken cancellationToken) =>
            {
                var command      = Mappers.ModelConfigRequestMapper.ToCommand(request, refId: refId);
                var updatedRefId = await mediator.Send(request: command, cancellationToken: cancellationToken);
                return Results.Ok(updatedRefId);
            })
            .WithName("RotateProviderApiKey")
            .WithSummary("Rotate provider API key")
            .WithDescription("Encrypts and replaces the stored API key for an existing provider.")
            .Accepts<RotateProviderApiKeyRequest>("application/json")
            .Produces<string>(StatusCodes.Status200OK, "application/json")
            .ProducesValidationProblem(StatusCodes.Status400BadRequest)
            .ProducesProblem(StatusCodes.Status404NotFound);

        group.MapPatch("/{refId}/status", async (
                [Description("Unique reference ID of the provider.")] string refId,
                [FromBody] SetProviderActiveRequest request,
                ISender mediator,
                CancellationToken cancellationToken) =>
            {
                var command      = Mappers.ModelConfigRequestMapper.ToCommand(request, refId: refId);
                var updatedRefId = await mediator.Send(request: command, cancellationToken: cancellationToken);
                return Results.Ok(updatedRefId);
            })
            .WithName("SetProviderActive")
            .WithSummary("Activate or deactivate provider")
            .WithDescription("Updates the active status of an AI provider.")
            .Accepts<SetProviderActiveRequest>("application/json")
            .Produces<string>(StatusCodes.Status200OK, "application/json")
            .ProducesProblem(StatusCodes.Status404NotFound);

        group.MapDelete("/{refId}", async (
                [Description("Unique reference ID of the provider.")] string refId,
                ISender mediator,
                CancellationToken cancellationToken) =>
            {
                var deletedRefId = await mediator.Send(
                    request:           new DeleteProviderCommand(RefId: refId),
                    cancellationToken: cancellationToken);
                return Results.Ok(deletedRefId);
            })
            .WithName("DeleteProvider")
            .WithSummary("Delete an AI provider")
            .WithDescription("Soft-deletes a provider and all its child models.")
            .Produces<string>(StatusCodes.Status200OK, "application/json")
            .ProducesProblem(StatusCodes.Status404NotFound);

        group.MapPost("/{refId}/models", async (
                [Description("Unique reference ID of the provider.")] string refId,
                [FromBody] AddModelRequest request,
                ISender mediator,
                CancellationToken cancellationToken) =>
            {
                var command    = Mappers.ModelConfigRequestMapper.ToCommand(request, providerRefId: refId);
                var modelRefId = await mediator.Send(request: command, cancellationToken: cancellationToken);
                return Results.Created($"/providers/{refId}/models/{modelRefId}", modelRefId);
            })
            .WithName("AddProviderModel")
            .WithSummary("Add model to provider")
            .WithDescription("Registers a new AI model under the specified provider.")
            .Accepts<AddModelRequest>("application/json")
            .Produces<string>(StatusCodes.Status201Created, "application/json")
            .ProducesValidationProblem(StatusCodes.Status400BadRequest)
            .ProducesProblem(StatusCodes.Status404NotFound);

        group.MapPut("/{refId}/models/{modelRefId}", async (
                [Description("Unique reference ID of the provider.")] string refId,
                [Description("Unique reference ID of the model.")] string modelRefId,
                [FromBody] UpdateModelRequest request,
                ISender mediator,
                CancellationToken cancellationToken) =>
            {
                var command      = Mappers.ModelConfigRequestMapper.ToCommand(request, providerRefId: refId, modelRefId: modelRefId);
                var updatedRefId = await mediator.Send(request: command, cancellationToken: cancellationToken);
                return Results.Ok(updatedRefId);
            })
            .WithName("UpdateProviderModel")
            .WithSummary("Update provider model")
            .WithDescription("Updates model name, intelligence level, or active status.")
            .Accepts<UpdateModelRequest>("application/json")
            .Produces<string>(StatusCodes.Status200OK, "application/json")
            .ProducesValidationProblem(StatusCodes.Status400BadRequest)
            .ProducesProblem(StatusCodes.Status404NotFound);

        group.MapDelete("/{refId}/models/{modelRefId}", async (
                [Description("Unique reference ID of the provider.")] string refId,
                [Description("Unique reference ID of the model.")] string modelRefId,
                ISender mediator,
                CancellationToken cancellationToken) =>
            {
                var deletedRefId = await mediator.Send(
                    request:           new RemoveModelCommand(ProviderRefId: refId, ModelRefId: modelRefId),
                    cancellationToken: cancellationToken);
                return Results.Ok(deletedRefId);
            })
            .WithName("RemoveProviderModel")
            .WithSummary("Remove provider model")
            .WithDescription("Soft-deletes a model from its parent provider.")
            .Produces<string>(StatusCodes.Status200OK, "application/json")
            .ProducesProblem(StatusCodes.Status404NotFound);

        return app;
    }
}
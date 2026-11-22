using FSH.Framework.Shared.Persistence;
using Mediator;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Routing;
using System.ComponentModel;
using System.Net.ServerSentEvents;
using System.Runtime.CompilerServices;
using Villsource.Modules.CoreAi.Contracts.v1.Chats.Commands;
using Villsource.Modules.CoreAi.Contracts.v1.Chats.Dtos;
using Villsource.Modules.CoreAi.Contracts.v1.Chats.Queries;

namespace Villsource.Modules.CoreAi.Features.v1.Chats.Endpoints;



public static class ChatEndpoints
{
    public static IEndpointRouteBuilder MapChatEndpoints(this IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/chats")
            .WithTags("Assistants")
            .RequireAuthorization()
            .ProducesProblem(StatusCodes.Status401Unauthorized)
            .ProducesProblem(StatusCodes.Status403Forbidden);

        group.MapGet("/", async (
                [AsParameters] SearchChatsQuery query,
                ISender mediator,
                CancellationToken cancellationToken) =>
            {
                var result = await mediator.Send(request: query, cancellationToken: cancellationToken);
                return Results.Ok(result);
            })
            .WithName("SearchChats")
            .WithSummary("Search chats")
            .WithDescription("Searches and paginates chats with optional keyword filtering and sorting.")
            .Produces<PagedResponse<ChatSummaryDto>>(StatusCodes.Status200OK, "application/json")
            .ProducesValidationProblem(StatusCodes.Status400BadRequest);

        group.MapGet("/{refId}", async (
                [Description("Unique reference ID of the chat.")]
                string refId,
                ISender mediator,
                CancellationToken cancellationToken) =>
            {
                var result = await mediator.Send(
                    request: new GetChatByRefIdQuery(RefId: refId),
                    cancellationToken: cancellationToken);
                return Results.Ok(result);
            })
            .WithName("GetChat")
            .WithSummary("Get chat by reference ID")
            .WithDescription("Retrieves chat metadata and active messages.")
            .Produces<ChatDetailDto>(StatusCodes.Status200OK, "application/json")
            .ProducesProblem(StatusCodes.Status404NotFound);

        group.MapGet("/{refId}/history", async (
                [Description("Unique reference ID of the chat.")]
                string refId,
                ISender mediator,
                CancellationToken cancellationToken) =>
            {
                var result = await mediator.Send(
                    request: new GetChatHistoryQuery(RefId: refId),
                    cancellationToken: cancellationToken);
                return Results.Ok(result);
            })
            .WithName("GetChatHistory")
            .WithSummary("Get summarized chat history for LLM context")
            .WithDescription(
                "Returns the system prompt merged with conversation summary plus recent messages starting from the summary watermark.")
            .Produces<IReadOnlyList<ChatHistoryMessageDto>>(StatusCodes.Status200OK, "application/json")
            .ProducesProblem(StatusCodes.Status404NotFound);

        group.MapPost("/", async (
                [FromBody] CreateChatCommand command,
                ISender mediator,
                CancellationToken cancellationToken) =>
            {
                var refId = await mediator.Send(request: command, cancellationToken: cancellationToken);
                return Results.CreatedAtRoute(
                    routeName: "GetChat",
                    routeValues: new { refId },
                    value: refId);
            })
            .WithName("CreateChat")
            .WithSummary("Create a chat")
            .WithDescription("Creates a new chat session with an optional initial system prompt.")
            .Accepts<CreateChatCommand>("application/json")
            .Produces<string>(StatusCodes.Status201Created, "application/json")
            .ProducesValidationProblem(StatusCodes.Status400BadRequest);

        group.MapPatch("/{refId}/name", async (
                [Description("Unique reference ID of the chat.")]
                string refId,
                [FromBody] RenameChatRequest request,
                ISender mediator,
                CancellationToken cancellationToken) =>
            {
                var command = Mappers.ChatRequestMapper.ToCommand(request, refId: refId);
                var updatedRefId = await mediator.Send(request: command, cancellationToken: cancellationToken);
                return Results.Ok(updatedRefId);
            })
            .WithName("RenameChat")
            .WithSummary("Rename a chat")
            .WithDescription("Updates the display title of an existing chat.")
            .Accepts<RenameChatRequest>("application/json")
            .Produces<string>(StatusCodes.Status200OK, "application/json")
            .ProducesValidationProblem(StatusCodes.Status400BadRequest)
            .ProducesProblem(StatusCodes.Status404NotFound);

        group.MapPost("/{refId}/prompt/stream", async (
                [Description("Unique reference ID of the chat.")] string refId,
                [FromBody] StreamChatPromptRequest request,
                ISender mediator,
                CancellationToken cancellationToken) =>
            {
                var command = Mappers.ChatMapper.ToCommand(request, chatRefId: refId);
                var stream  = await mediator.Send(request: command, cancellationToken: cancellationToken);

                return TypedResults.ServerSentEvents(ToSseItemsAsync(stream, cancellationToken));

                static async IAsyncEnumerable<SseItem<ChatStreamChunk>> ToSseItemsAsync(
                    IAsyncEnumerable<ChatStreamChunk> source,
                    [EnumeratorCancellation] CancellationToken ct)
                {
                    await foreach (var chunk in source.WithCancellation(ct).ConfigureAwait(false))
                    {
                        yield return new SseItem<ChatStreamChunk>(
                            data:      chunk,
                            eventType: chunk.EventType);
                    }
                }
            })
            .WithName("StreamChatPrompt")
            .WithSummary("Stream AI response for a chat prompt")
            .WithDescription("Appends the user prompt, streams reasoning and assistant tokens via Server-Sent Events (SSE), and persists the assistant reply.")
            .Accepts<StreamChatPromptRequest>("application/json")
            .Produces(StatusCodes.Status200OK, contentType: "text/event-stream")
            .ProducesValidationProblem(StatusCodes.Status400BadRequest)
            .ProducesProblem(StatusCodes.Status404NotFound);

        group.MapPut("/{refId}/summary", async (
                [Description("Unique reference ID of the chat.")]
                string refId,
                [FromBody] UpdateChatSummaryRequest request,
                ISender mediator,
                CancellationToken cancellationToken) =>
            {
                var command = Mappers.ChatRequestMapper.ToCommand(request, chatRefId: refId);
                var updatedRefId = await mediator.Send(request: command, cancellationToken: cancellationToken);
                return Results.Ok(updatedRefId);
            })
            .WithName("UpdateChatSummary")
            .WithSummary("Update chat summary checkpoint")
            .WithDescription("Updates the rolling conversation summary and watermark message reference ID.")
            .Accepts<UpdateChatSummaryRequest>("application/json")
            .Produces<string>(StatusCodes.Status200OK, "application/json")
            .ProducesValidationProblem(StatusCodes.Status400BadRequest)
            .ProducesProblem(StatusCodes.Status404NotFound);

        group.MapDelete("/{refId}", async (
                [Description("Unique reference ID of the chat.")]
                string refId,
                ISender mediator,
                CancellationToken cancellationToken) =>
            {
                var deletedRefId = await mediator.Send(
                    request: new DeleteChatCommand(RefId: refId),
                    cancellationToken: cancellationToken);
                return Results.Ok(deletedRefId);
            })
            .WithName("DeleteChat")
            .WithSummary("Delete a chat")
            .WithDescription("Soft-deletes a chat and all its messages.")
            .Produces<string>(StatusCodes.Status200OK, "application/json")
            .ProducesProblem(StatusCodes.Status404NotFound);

        return app;
    }
}
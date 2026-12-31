using System.Text.Json;
using FSH.Framework.Shared.Identity.Authorization;
using FSH.Framework.Shared.Persistence;
using FSH.Framework.Web.Idempotency;
using Mediator;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Routing;
using Villsource.BuzMag.Approval.Contracts.Authorization;
using Villsource.BuzMag.Approval.Contracts.Dtos;
using Villsource.BuzMag.Approval.Contracts.v1;

namespace Villsource.BuzMag.Approval.Features.v1.Endpoints;

public static class ApprovalEndpoints
{
    public static IEndpointRouteBuilder MapApprovalEndpoints(this IEndpointRouteBuilder app)
    {
        ArgumentNullException.ThrowIfNull(app);

        RouteGroupBuilder group = app.MapGroup("")
            .RequireAuthorization()
            .ProducesProblem(StatusCodes.Status401Unauthorized)
            .ProducesProblem(StatusCodes.Status403Forbidden);

        // Literal /documents/* routes MUST be registered before parameterized /documents/{documentRefId}.
        MapDocumentReadEndpoints(group);
        // Literal /inbox/* routes MUST be registered before /inbox.
        MapInboxEndpoints(group);
        MapDocumentActionEndpoints(group);
        // Parameterized /documents/{documentRefId} MUST be registered last among /documents/* GET routes.
        MapDocumentDetailEndpoint(group);

        return app;
    }

    private static void MapDocumentReadEndpoints(RouteGroupBuilder group)
    {
        group.MapGet("/documents/my-submissions", async (
                [AsParameters] ListMySubmittedApprovalsQuery query,
                ISender mediator,
                CancellationToken cancellationToken) =>
                Results.Ok(await mediator.Send(query, cancellationToken).ConfigureAwait(false)))
            .RequirePermission(ApprovalPermissions.Documents.View)
            .WithName("ListMySubmittedApprovals")
            .WithSummary("List approval documents submitted by the current user")
            .Produces<PagedResponse<ApprovalDocumentSummaryDto>>(StatusCodes.Status200OK);

        group.MapGet("/documents/submitted-for-me", async (
                [AsParameters] ListApprovalsSubmittedForMeQuery query,
                ISender mediator,
                CancellationToken cancellationToken) =>
                Results.Ok(await mediator.Send(query, cancellationToken).ConfigureAwait(false)))
            .RequirePermission(ApprovalPermissions.Documents.View)
            .WithName("ListApprovalsSubmittedForMe")
            .WithSummary("List approval documents submitted on behalf of the current user")
            .Produces<PagedResponse<ApprovalDocumentSummaryDto>>(StatusCodes.Status200OK);

        group.MapGet("/documents/by-source/{source}/{documentType}/{documentNo}", async (
                string source,
                string documentType,
                string documentNo,
                ISender mediator,
                CancellationToken cancellationToken) =>
                Results.Ok(await mediator.Send(
                    new GetApprovalBySourceQuery(source, documentType, documentNo),
                    cancellationToken).ConfigureAwait(false)))
            .RequirePermission(ApprovalPermissions.Documents.View)
            .WithName("GetApprovalBySource")
            .WithSummary("Get the latest approval document detail by source document identity")
            .Produces<ApprovalDocumentDetailDto>(StatusCodes.Status200OK)
            .ProducesProblem(StatusCodes.Status404NotFound);
    }

    private static void MapInboxEndpoints(RouteGroupBuilder group)
    {
        group.MapGet("/inbox/count", async (
                ISender mediator,
                CancellationToken cancellationToken) =>
                Results.Ok(await mediator.Send(new GetApprovalInboxCountQuery(), cancellationToken).ConfigureAwait(false)))
            .RequirePermission(ApprovalPermissions.Inbox.View)
            .WithName("GetApprovalInboxCount")
            .WithSummary("Get pending and overdue approval inbox counts for the current user")
            .Produces<ApprovalInboxCountDto>(StatusCodes.Status200OK);

        group.MapGet("/inbox/history", async (
                [AsParameters] ListApprovalInboxHistoryQuery query,
                ISender mediator,
                CancellationToken cancellationToken) =>
                Results.Ok(await mediator.Send(query, cancellationToken).ConfigureAwait(false)))
            .RequirePermission(ApprovalPermissions.Inbox.View)
            .WithName("ListApprovalInboxHistory")
            .WithSummary("List all approval reviews assigned to the current user including completed history")
            .Produces<PagedResponse<ApprovalInboxHistoryItemDto>>(StatusCodes.Status200OK);

        group.MapGet("/inbox", async (
                [AsParameters] ListApprovalInboxQuery query,
                ISender mediator,
                CancellationToken cancellationToken) =>
                Results.Ok(await mediator.Send(query, cancellationToken).ConfigureAwait(false)))
            .RequirePermission(ApprovalPermissions.Inbox.View)
            .WithName("ListApprovalInbox")
            .WithSummary("List approval reviews awaiting action by the current user")
            .Produces<PagedResponse<ApprovalInboxItemDto>>(StatusCodes.Status200OK);
    }

    private static void MapDocumentActionEndpoints(RouteGroupBuilder group)
    {
        group.MapGet("/documents/{documentRefId}/logs", async (
                string documentRefId,
                ISender mediator,
                CancellationToken cancellationToken) =>
                Results.Ok(await mediator.Send(new GetApprovalLogsQuery(documentRefId), cancellationToken).ConfigureAwait(false)))
            .RequirePermission(ApprovalPermissions.Documents.View)
            .WithName("GetApprovalLogs")
            .WithSummary("Get immutable audit logs for an approval document")
            .Produces<IReadOnlyList<ApprovalLogItemDto>>(StatusCodes.Status200OK)
            .ProducesProblem(StatusCodes.Status404NotFound);

        group.MapGet("/documents/{documentRefId}/actions", async (
                string documentRefId,
                ISender mediator,
                CancellationToken cancellationToken) =>
                Results.Ok(await mediator.Send(
                    new GetAvailableApprovalActionsQuery(documentRefId),
                    cancellationToken).ConfigureAwait(false)))
            .RequirePermission(ApprovalPermissions.Actions.View)
            .WithName("GetAvailableApprovalActions")
            .WithSummary("Get available approval actions and dynamic UI metadata for the current user")
            .Produces<AvailableApprovalActionsDto>(StatusCodes.Status200OK)
            .ProducesProblem(StatusCodes.Status404NotFound);

        MapSubmitApprovalActionEndpoint(group);

        group.MapPost("/documents/{documentRefId}/comments", async (
                string documentRefId,
                [FromBody] AddApprovalCommentRequest request,
                ISender mediator,
                CancellationToken cancellationToken) =>
                Results.Ok(await mediator.Send(
                    new AddApprovalCommentCommand(documentRefId, request.Comment),
                    cancellationToken).ConfigureAwait(false)))
            .RequirePermission(ApprovalPermissions.Comments.Create)
            .WithName("AddApprovalComment")
            .WithSummary("Add a review comment to an active approval document without completing the review")
            .Produces<ApprovalLogItemDto>(StatusCodes.Status200OK)
            .ProducesProblem(StatusCodes.Status400BadRequest)
            .ProducesProblem(StatusCodes.Status404NotFound);

        group.MapPost("/documents/{documentRefId}/withdraw", async (
                string documentRefId,
                [FromBody] WithdrawApprovalDocumentRequest? request,
                ISender mediator,
                CancellationToken cancellationToken) =>
                Results.Ok(await mediator.Send(
                    new WithdrawApprovalDocumentCommand(documentRefId, request?.Reason),
                    cancellationToken).ConfigureAwait(false)))
            .RequirePermission(ApprovalPermissions.Documents.Withdraw)
            .WithName("WithdrawApprovalDocument")
            .WithSummary("Withdraw an active approval document")
            .Produces<bool>(StatusCodes.Status200OK)
            .ProducesProblem(StatusCodes.Status404NotFound)
            .ProducesProblem(StatusCodes.Status409Conflict);
    }

    private static void MapSubmitApprovalActionEndpoint(RouteGroupBuilder group)
    {
        group.MapPost("/documents/{documentRefId}/actions", async (
                string documentRefId,
                [FromBody] SubmitApprovalActionRequest request,
                ISender mediator,
                CancellationToken cancellationToken) =>
            {
                string? actionInputJson = request.ActionInput is { ValueKind: not JsonValueKind.Undefined and not JsonValueKind.Null } input
                    ? input.GetRawText()
                    : null;

                var command = new SubmitApprovalActionCommand(
                    DocumentRefId: documentRefId,
                    Action: request.Action,
                    Comment: request.Comment,
                    ActionInputJson: actionInputJson,
                    ReviewRefId: request.ReviewRefId);

                return Results.Ok(await mediator.Send(command, cancellationToken).ConfigureAwait(false));
            })
            .RequirePermission(ApprovalPermissions.Actions.Execute)
            .WithIdempotency()
            .WithName("SubmitApprovalAction")
            .WithSummary("Submit an approval review decision or custom action")
            .Produces<SubmitApprovalActionResponse>(StatusCodes.Status200OK)
            .ProducesProblem(StatusCodes.Status400BadRequest)
            .ProducesProblem(StatusCodes.Status404NotFound)
            .ProducesProblem(StatusCodes.Status409Conflict)
            .ProducesProblem(StatusCodes.Status422UnprocessableEntity);
    }

    private static void MapDocumentDetailEndpoint(RouteGroupBuilder group)
    {
        group.MapGet("/documents/{documentRefId}", async (
                string documentRefId,
                ISender mediator,
                CancellationToken cancellationToken) =>
                Results.Ok(await mediator.Send(
                    new GetApprovalDocumentDetailQuery(documentRefId),
                    cancellationToken).ConfigureAwait(false)))
            .RequirePermission(ApprovalPermissions.Documents.View)
            .WithName("GetApprovalDocumentDetail")
            .WithSummary("Get approval document details, stages, reviews, and attempt history")
            .Produces<ApprovalDocumentDetailDto>(StatusCodes.Status200OK)
            .ProducesProblem(StatusCodes.Status404NotFound);
    }
}

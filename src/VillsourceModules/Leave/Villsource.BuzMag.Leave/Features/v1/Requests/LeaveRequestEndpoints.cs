using FSH.Framework.Shared.Identity.Authorization;
using FSH.Framework.Shared.Persistence;
using Mediator;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Routing;
using Villsource.BuzMag.Leave.Contracts.Authorization;
using Villsource.BuzMag.Leave.Contracts.v1.Requests;

namespace Villsource.BuzMag.Leave.Features.v1.Requests;

public static class LeaveRequestEndpoints
{
    public static IEndpointRouteBuilder MapLeaveRequestEndpoints(this IEndpointRouteBuilder app)
    {
        RouteGroupBuilder group = app.MapGroup("/requests")
            .RequireAuthorization()
            .ProducesProblem(StatusCodes.Status401Unauthorized)
            .ProducesProblem(StatusCodes.Status403Forbidden);

        MapRequestReadEndpoints(group);
        MapRequestDraftEndpoints(group);
        MapRequestSubmissionEndpoints(group);
        MapRequestCallbackEndpoints(group);

        return app;
    }

    private static void MapRequestReadEndpoints(RouteGroupBuilder group)
    {
        group.MapGet("/", async (
                [AsParameters] SearchLeaveRequestsQuery query,
                ISender mediator,
                CancellationToken cancellationToken) =>
                Results.Ok(await mediator.Send(query, cancellationToken).ConfigureAwait(false)))
            .RequirePermission(LeavePermissions.Requests.View)
            .WithName("SearchLeaveRequests")
            .WithSummary("Search leave requests")
            .Produces<PagedResponse<LeaveRequestDto>>(StatusCodes.Status200OK);

        group.MapGet("/{refId}", async (
                string refId,
                ISender mediator,
                CancellationToken cancellationToken) =>
                Results.Ok(await mediator.Send(new GetLeaveRequestByRefIdQuery(refId), cancellationToken).ConfigureAwait(false)))
            .RequirePermission(LeavePermissions.Requests.View)
            .WithName("GetLeaveRequestByRefId")
            .WithSummary("Get leave request by reference ID")
            .Produces<LeaveRequestDto>(StatusCodes.Status200OK)
            .ProducesProblem(StatusCodes.Status404NotFound);

        group.MapPost("/preview", async (
                [FromBody] PreviewLeaveRequestQuery query,
                ISender mediator,
                CancellationToken cancellationToken) =>
                Results.Ok(await mediator.Send(query, cancellationToken).ConfigureAwait(false)))
            .RequirePermission(LeavePermissions.Requests.View)
            .WithName("PreviewLeaveRequest")
            .WithSummary("Preview leave calculation, day breakdown, overlap, and balance check")
            .Produces<LeaveCalculationResultDto>(StatusCodes.Status200OK)
            .ProducesProblem(StatusCodes.Status404NotFound)
            .ProducesProblem(StatusCodes.Status422UnprocessableEntity);
    }

    private static void MapRequestDraftEndpoints(RouteGroupBuilder group)
    {
        group.MapPost("/", async (
                [FromBody] CreateLeaveRequestDraftCommand command,
                ISender mediator,
                CancellationToken cancellationToken) =>
            {
                string refId = await mediator.Send(command, cancellationToken).ConfigureAwait(false);
                return Results.CreatedAtRoute("GetLeaveRequestByRefId", new { refId }, refId);
            })
            .RequirePermission(LeavePermissions.Requests.Create)
            .WithName("CreateLeaveRequestDraft")
            .WithSummary("Create a draft leave request")
            .Produces<string>(StatusCodes.Status201Created)
            .ProducesProblem(StatusCodes.Status404NotFound);

        group.MapPut("/{refId}", async (
                string refId,
                [FromBody] UpdateLeaveRequestDraftRequest request,
                ISender mediator,
                CancellationToken cancellationToken) =>
            {
                var command = new UpdateLeaveRequestDraftCommand(
                    refId,
                    request.LeaveTypeRefId,
                    request.StartDate,
                    request.EndDate,
                    request.Portion,
                    request.RequestedHoursPerDay,
                    request.Reason,
                    request.AttachmentRefs);
                await mediator.Send(command, cancellationToken).ConfigureAwait(false);
                return Results.NoContent();
            })
            .RequirePermission(LeavePermissions.Requests.Update)
            .WithName("UpdateLeaveRequestDraft")
            .WithSummary("Update a draft or returned leave request")
            .Produces(StatusCodes.Status204NoContent)
            .ProducesProblem(StatusCodes.Status404NotFound)
            .ProducesProblem(StatusCodes.Status409Conflict);
    }

    private static void MapRequestSubmissionEndpoints(RouteGroupBuilder group)
    {
        group.MapPost("/{refId}/submit", async (
                string refId,
                [FromBody] SubmitLeaveRequestBody? body,
                ISender mediator,
                CancellationToken cancellationToken) =>
                Results.Ok(await mediator.Send(
                    new SubmitLeaveRequestCommand(refId, body?.ActorId),
                    cancellationToken).ConfigureAwait(false)))
            .RequirePermission(LeavePermissions.Requests.Submit)
            .WithName("SubmitLeaveRequest")
            .WithSummary("Submit a draft or returned leave request into Elsa approval workflow")
            .Produces<LeaveSubmissionResultDto>(StatusCodes.Status200OK)
            .ProducesProblem(StatusCodes.Status404NotFound)
            .ProducesProblem(StatusCodes.Status409Conflict)
            .ProducesProblem(StatusCodes.Status422UnprocessableEntity)
            .ProducesProblem(StatusCodes.Status502BadGateway);

        group.MapPost("/{refId}/cancel", async (
                string refId,
                [FromBody] CancelLeaveRequestBody? body,
                ISender mediator,
                CancellationToken cancellationToken) =>
                Results.Ok(await mediator.Send(
                    new CancelLeaveRequestCommand(refId, body?.ActorId, body?.Reason),
                    cancellationToken).ConfigureAwait(false)))
            .RequirePermission(LeavePermissions.Requests.Cancel)
            .WithName("CancelLeaveRequest")
            .WithSummary("Cancel a leave request and release or refund leave balance")
            .Produces<LeaveOutcomeResultDto>(StatusCodes.Status200OK)
            .ProducesProblem(StatusCodes.Status404NotFound)
            .ProducesProblem(StatusCodes.Status409Conflict);
    }

    private static void MapRequestCallbackEndpoints(RouteGroupBuilder group)
    {
        group.MapPost("/{refId}/approve", async (string refId, [FromBody] ApproveLeaveRequestBody body, ISender mediator, CancellationToken cancellationToken) =>
                Results.Ok(await mediator.Send(new ApproveLeaveRequestCommand(refId, body.WorkflowInstanceId, body.ActorId, body.Remark), cancellationToken).ConfigureAwait(false)))
            .RequirePermission(LeavePermissions.Requests.Callback)
            .WithName("ApproveLeaveRequest")
            .WithSummary("Idempotent Elsa workflow callback to approve a leave request")
            .Produces<LeaveOutcomeResultDto>(StatusCodes.Status200OK)
            .ProducesProblem(StatusCodes.Status404NotFound)
            .ProducesProblem(StatusCodes.Status409Conflict);

        group.MapPost("/{refId}/reject", async (string refId, [FromBody] RejectLeaveRequestBody body, ISender mediator, CancellationToken cancellationToken) =>
                Results.Ok(await mediator.Send(new RejectLeaveRequestCommand(refId, body.WorkflowInstanceId, body.ActorId, body.Reason), cancellationToken).ConfigureAwait(false)))
            .RequirePermission(LeavePermissions.Requests.Callback)
            .WithName("RejectLeaveRequest")
            .WithSummary("Idempotent Elsa workflow callback to reject a leave request")
            .Produces<LeaveOutcomeResultDto>(StatusCodes.Status200OK)
            .ProducesProblem(StatusCodes.Status404NotFound)
            .ProducesProblem(StatusCodes.Status409Conflict);

        group.MapPost("/{refId}/return", async (string refId, [FromBody] ReturnLeaveRequestBody body, ISender mediator, CancellationToken cancellationToken) =>
                Results.Ok(await mediator.Send(new ReturnLeaveRequestCommand(refId, body.WorkflowInstanceId, body.ActorId, body.Reason), cancellationToken).ConfigureAwait(false)))
            .RequirePermission(LeavePermissions.Requests.Callback)
            .WithName("ReturnLeaveRequest")
            .WithSummary("Idempotent Elsa workflow callback to return a leave request for revision")
            .Produces<LeaveOutcomeResultDto>(StatusCodes.Status200OK)
            .ProducesProblem(StatusCodes.Status404NotFound)
            .ProducesProblem(StatusCodes.Status409Conflict);
    }

    public sealed record SubmitLeaveRequestBody(string? ActorId = null);

    public sealed record CancelLeaveRequestBody(string? ActorId = null, string? Reason = null);

    public sealed record ApproveLeaveRequestBody(string WorkflowInstanceId, string? ActorId = null, string? Remark = null);

    public sealed record RejectLeaveRequestBody(string WorkflowInstanceId, string? ActorId = null, string? Reason = null);

    public sealed record ReturnLeaveRequestBody(string WorkflowInstanceId, string? ActorId = null, string? Reason = null);
}

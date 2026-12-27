using Mediator;
using Microsoft.Extensions.Logging.Abstractions;
using NSubstitute;
using Shouldly;
using Villsource.BuzMag.Leave.Contracts.Constants;
using Villsource.BuzMag.Leave.Contracts.v1.Requests;
using Villsource.BuzMag.Leave.Domain.LeaveTypes;
using Villsource.BuzMag.Leave.Domain.Requests;
using Villsource.BuzMag.Leave.Domain.Workflows;
using Villsource.BuzMag.Leave.Events;
using Villsource.BuzMag.Leave.Tests.Helpers;
using Villsource.BuzMag.Workflows.Contracts.Events;
using Xunit;

namespace Villsource.BuzMag.Leave.Tests;

public sealed class LeaveWorkflowStatusHandlerTests
{
    private readonly LeaveTestContextFactory _factory = new();

    [Fact]
    public void LeaveModuleConstants_Should_Build_Expected_Direct_Channel()
    {
        WorkflowStatusChannels.Build(
                LeaveModuleConstants.ModuleName,
                LeaveModuleConstants.LeaveRequestDocumentTypeCode)
            .ShouldBe("UpdateWfStatus:leave:lv");
    }

    [Theory]
    [InlineData("Approved")]
    [InlineData("approve")]
    public async Task HandleAsync_Should_Send_ApproveLeaveRequestCommand_For_Approved_Status(string status)
    {
        await using var db = _factory.CreateContext();
        var req = await SeedSubmittedRequestAsync(db, "LV-2026120001", "inst-approve-1");

        var sender = Substitute.For<ISender>();
        var handler = new LeaveRequestWorkflowStatusHandler(
            db,
            sender,
            NullLogger<LeaveRequestWorkflowStatusHandler>.Instance);

        var statusEvent = CreateEvent(
            workflowInstanceId: "inst-approve-1",
            correlationId: $"leave:{req.ReferenceId}:1",
            status: status,
            reason: "Approved by manager",
            context: new Dictionary<string, object?> { ["approvedBy"] = "mgr-1" });

        await handler.HandleAsync(statusEvent);

        await sender.Received(1).Send(
            Arg.Is<ApproveLeaveRequestCommand>(c =>
                c.LeaveRequestRefId == req.ReferenceId &&
                c.WorkflowInstanceId == "inst-approve-1" &&
                c.ActorId == "mgr-1" &&
                c.Remark == "Approved by manager"),
            Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task HandleAsync_Should_Send_RejectLeaveRequestCommand_For_Rejected_Status()
    {
        await using var db = _factory.CreateContext();
        var req = await SeedSubmittedRequestAsync(db, "LV-2026120002", "inst-reject-1");

        var sender = Substitute.For<ISender>();
        var handler = new LeaveRequestWorkflowStatusHandler(
            db,
            sender,
            NullLogger<LeaveRequestWorkflowStatusHandler>.Instance);

        await handler.HandleAsync(CreateEvent(
            workflowInstanceId: "inst-reject-1",
            correlationId: $"leave:{req.ReferenceId}:1",
            status: "Rejected",
            reason: "Team overlap",
            context: new Dictionary<string, object?> { ["actorId"] = "mgr-2" }));

        await sender.Received(1).Send(
            Arg.Is<RejectLeaveRequestCommand>(c =>
                c.LeaveRequestRefId == req.ReferenceId &&
                c.WorkflowInstanceId == "inst-reject-1" &&
                c.ActorId == "mgr-2" &&
                c.Reason == "Team overlap"),
            Arg.Any<CancellationToken>());
    }

    [Theory]
    [InlineData("Return")]
    [InlineData("Returned")]
    public async Task HandleAsync_Should_Send_ReturnLeaveRequestCommand_For_Returned_Or_Revision_Status(string status)
    {
        await using var db = _factory.CreateContext();
        var req = await SeedSubmittedRequestAsync(db, "LV-2026120003", "inst-return-1");

        var sender = Substitute.For<ISender>();
        var handler = new LeaveRequestWorkflowStatusHandler(
            db,
            sender,
            NullLogger<LeaveRequestWorkflowStatusHandler>.Instance);

        await handler.HandleAsync(CreateEvent(
            workflowInstanceId: "inst-return-1",
            correlationId: $"leave:{req.ReferenceId}:1",
            status: status,
            reason: "Attach medical cert"));

        await sender.Received(1).Send(
            Arg.Is<ReturnLeaveRequestCommand>(c =>
                c.LeaveRequestRefId == req.ReferenceId &&
                c.WorkflowInstanceId == "inst-return-1" &&
                c.Reason == "Attach medical cert"),
            Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task HandleAsync_Should_Resolve_By_Execution_CorrelationId_And_Send_CancelLeaveRequestCommand()
    {
        await using var db = _factory.CreateContext();
        var req = await SeedSubmittedRequestAsync(db, "LV-2026120004", "inst-cancel-1");

        var execution = LeaveWorkflowExecution.Create(
            req.Id,
            1,
            "wf-leave",
            $"leave:{req.ReferenceId}:1",
            "{}",
            "emp-1",
            DateTimeOffset.UtcNow);
        execution.MarkDispatched("inst-cancel-1", 1);
        await db.LeaveWorkflowExecutions.AddAsync(execution, CancellationToken.None);
        await db.SaveChangesAsync(CancellationToken.None);

        var sender = Substitute.For<ISender>();
        var handler = new LeaveRequestWorkflowStatusHandler(
            db,
            sender,
            NullLogger<LeaveRequestWorkflowStatusHandler>.Instance);

        await handler.HandleAsync(CreateEvent(
            workflowInstanceId: "inst-different-or-fallback",
            correlationId: $"leave:{req.ReferenceId}:1",
            status: "Cancelled",
            reason: "Withdrawn by requester"));

        await sender.DidNotReceiveWithAnyArgs().Send(default(CancelLeaveRequestCommand)!, default);

        await handler.HandleAsync(CreateEvent(
            workflowInstanceId: "inst-cancel-1",
            correlationId: $"leave:{req.ReferenceId}:1",
            status: "Cancelled",
            reason: "Withdrawn by requester"));

        await sender.Received(1).Send(
            Arg.Is<CancelLeaveRequestCommand>(c =>
                c.LeaveRequestRefId == req.ReferenceId &&
                c.Reason == "Withdrawn by requester"),
            Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task HandleAsync_Should_Ignore_Unsupported_Status_Without_Throwing()
    {
        await using var db = _factory.CreateContext();
        var req = await SeedSubmittedRequestAsync(db, "LV-2026120005", "inst-other-1");

        var sender = Substitute.For<ISender>();
        var handler = new LeaveRequestWorkflowStatusHandler(
            db,
            sender,
            NullLogger<LeaveRequestWorkflowStatusHandler>.Instance);

        await Should.NotThrowAsync(() => handler.HandleAsync(CreateEvent(
            workflowInstanceId: "inst-other-1",
            correlationId: $"leave:{req.ReferenceId}:1",
            status: "InReview")));

        await sender.DidNotReceiveWithAnyArgs().Send(default(ApproveLeaveRequestCommand)!, CancellationToken.None);
        await sender.DidNotReceiveWithAnyArgs().Send(default(RejectLeaveRequestCommand)!, CancellationToken.None);
        await sender.DidNotReceiveWithAnyArgs().Send(default(ReturnLeaveRequestCommand)!, CancellationToken.None);
        await sender.DidNotReceiveWithAnyArgs().Send(default(CancelLeaveRequestCommand)!, CancellationToken.None);
    }

    private static async Task<LeaveRequest> SeedSubmittedRequestAsync(
        Data.LeaveDbContext db,
        string requestNo,
        string workflowInstanceId)
    {
        var leaveType = LeaveType.Create("AL", "Annual Leave");
        var req = LeaveRequest.CreateDraft(
            requestNo,
            "WRK-001",
            leaveType.Id,
            new DateOnly(2026, 12, 28),
            new DateOnly(2026, 12, 30),
            LeaveDayPortion.FullDay,
            null,
            LeaveUnitType.FullDay);
        req.MarkSubmitted(DateTimeOffset.UtcNow, workflowInstanceId);

        await db.LeaveTypes.AddAsync(leaveType, CancellationToken.None);
        await db.LeaveRequests.AddAsync(req, CancellationToken.None);
        await db.SaveChangesAsync(CancellationToken.None);
        return req;
    }

    private static WorkflowStatusUpdatedIntegrationEvent CreateEvent(
        string workflowInstanceId,
        string correlationId,
        string status,
        string? reason = null,
        IReadOnlyDictionary<string, object?>? context = null) =>
        new(
            Id: Guid.CreateVersion7(),
            OccurredOnUtc: DateTime.UtcNow,
            TenantId: "tenant-1",
            CorrelationId: correlationId,
            Source: "Workflows",
            SourceName: LeaveModuleConstants.ModuleName,
            ObjectType: LeaveModuleConstants.LeaveRequestDocumentTypeCode,
            WorkflowDefinitionId: "wf-leave",
            WorkflowInstanceId: workflowInstanceId,
            Status: status,
            Reason: reason,
            Context: context);
}

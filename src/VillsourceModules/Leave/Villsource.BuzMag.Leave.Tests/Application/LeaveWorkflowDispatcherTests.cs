using NSubstitute;
using Shouldly;
using Villsource.BuzMag.Approval.Contracts.Services;
using Villsource.BuzMag.Leave.Contracts.Constants;
using Villsource.BuzMag.Leave.Contracts.v1.Requests;
using Villsource.BuzMag.Leave.Domain.Identifiers;
using Villsource.BuzMag.Leave.Domain.LeaveTypes;
using Villsource.BuzMag.Leave.Domain.Requests;
using Villsource.BuzMag.Leave.Domain.Specs;
using Villsource.BuzMag.Leave.Domain.ValueObjects;
using Villsource.BuzMag.Leave.Services.Workflows;
using Xunit;

namespace Villsource.BuzMag.Leave.Tests.Application;

public sealed class LeaveWorkflowDispatcherTests
{
    [Fact]
    public async Task DispatchAsync_Returns_Failure_Without_Throwing_When_Approval_Throws()
    {
        IApprovalService approvalService = Substitute.For<IApprovalService>();
        ILeaveActorResolver actorResolver = Substitute.For<ILeaveActorResolver>();

        actorResolver.ResolveInitiatorPersonRefIdAsync(Arg.Any<string?>(), Arg.Any<string?>(), Arg.Any<CancellationToken>())
            .Returns("PER-INIT");
        approvalService.SubmitAsync(Arg.Any<SubmitApprovalRequest>(), Arg.Any<CancellationToken>())
            .Returns<SubmitApprovalResult>(_ => throw new InvalidOperationException("Approval unavailable"));

        var dispatcher = new LeaveWorkflowDispatcher(approvalService, actorResolver);
        LeaveWorkflowDispatchContext context = BuildDispatchContext();

        LeaveWorkflowDispatchOutcome outcome = await dispatcher.DispatchAsync(context, CancellationToken.None);

        outcome.Succeeded.ShouldBeFalse();
        outcome.WorkflowInstanceId.ShouldBeNull();
        outcome.ErrorMessage.ShouldBe("Approval unavailable");
    }

    [Fact]
    public async Task DispatchAsync_Marks_Execution_Dispatched_On_Success()
    {
        IApprovalService approvalService = Substitute.For<IApprovalService>();
        ILeaveActorResolver actorResolver = Substitute.For<ILeaveActorResolver>();

        actorResolver.ResolveInitiatorPersonRefIdAsync(Arg.Any<string?>(), Arg.Any<string?>(), Arg.Any<CancellationToken>())
            .Returns("PER-INIT");
        approvalService.SubmitAsync(Arg.Any<SubmitApprovalRequest>(), Arg.Any<CancellationToken>())
            .Returns(SubmitApprovalResult.Success("doc-1", 1, "wf-inst-99", "corr-1"));

        var dispatcher = new LeaveWorkflowDispatcher(approvalService, actorResolver);
        LeaveWorkflowDispatchContext context = BuildDispatchContext();

        LeaveWorkflowDispatchOutcome outcome = await dispatcher.DispatchAsync(context, CancellationToken.None);

        outcome.Succeeded.ShouldBeTrue();
        outcome.WorkflowInstanceId.ShouldBe(WorkflowInstanceKey.From("wf-inst-99"));
        outcome.Execution.DispatchStatus.ShouldBe(WorkflowDispatchStatus.Dispatched);
        outcome.Execution.WorkflowInstanceId.ShouldBe(WorkflowInstanceKey.From("wf-inst-99"));
    }

    private static LeaveWorkflowDispatchContext BuildDispatchContext()
    {
        LeaveType leaveType = LeaveType.Create(new CreateLeaveTypeSpec(
            LeaveCode.From("ANNUAL"),
            "Annual Leave",
            null,
            new LeaveTypeCapabilities(AllowFullDay: true)));

        var start = new DateOnly(2027, 7, 1);
        LeaveRequest request = LeaveRequest.CreateDraft(new LeaveRequestDraftSpec(
            LeaveRequestNo.Generate(start),
            EmployeeRefId.From("EMP-1"),
            leaveType.Id,
            LeaveDateRange.Create(start, start),
            LeaveDurationSpec.Create(LeaveDayPortion.FullDay)));

        var employeeContext = new LeaveEmployeeWorkflowContext(
            EmployeeRefId.From("EMP-1"),
            "PER-1",
            "E001",
            "Jane Doe",
            BranchRefId.From("BR-1"),
            "DEPT-1",
            "MGR-1");

        var calc = new LeaveCalculationResultDto(
            "EMP-1",
            leaveType.ReferenceId.Value,
            2027,
            start,
            start,
            LeaveDayPortion.FullDay.Key,
            LeaveUnitType.FullDay.Key,
            1m,
            10m,
            true,
            false,
            [],
            []);

        return new LeaveWorkflowDispatchContext(
            request,
            leaveType,
            WorkflowDefinitionKey.From("leave-approval-wf"),
            "root",
            1,
            employeeContext,
            calc,
            "user-1",
            DateTimeOffset.UtcNow);
    }
}

using FSH.Framework.Core.Exceptions;
using Shouldly;
using Villsource.BuzMag.Leave.Contracts.Constants;
using Villsource.BuzMag.Leave.Domain.Identifiers;
using Villsource.BuzMag.Leave.Domain.LeaveTypes;
using Villsource.BuzMag.Leave.Domain.Requests;
using Villsource.BuzMag.Leave.Domain.Specs;
using Villsource.BuzMag.Leave.Domain.ValueObjects;
using Xunit;

namespace Villsource.BuzMag.Leave.Tests.Domain;

public sealed class LeaveRequestLifecycleTests
{
    [Fact]
    public void Workflow_Callbacks_Detect_Apply_Idempotent_And_Stale_Cases()
    {
        LeaveRequest request = CreateDraftRequest();
        WorkflowInstanceKey instance1 = WorkflowInstanceKey.From("wf-1");
        WorkflowInstanceKey instance2 = WorkflowInstanceKey.From("wf-2");

        request.MarkSubmitted(DateTimeOffset.UtcNow, instance1);

        request.EvaluateWorkflowCallback(instance1, LeaveRequestStatus.Approved)
            .ShouldBe(WorkflowCallbackDisposition.Apply);
        request.EvaluateWorkflowCallback(instance2, LeaveRequestStatus.Approved)
            .ShouldBe(WorkflowCallbackDisposition.StaleOrInvalidCallback);

        request.MarkApproved("APPROVED");
        request.EvaluateWorkflowCallback(instance1, LeaveRequestStatus.Approved)
            .ShouldBe(WorkflowCallbackDisposition.AlreadyInTargetState);
    }

    [Fact]
    public void Cancellation_Disposition_Matches_Request_Status()
    {
        LeaveRequest request = CreateDraftRequest();
        request.EvaluateCancellation().ShouldBe(CancellationDisposition.CancelDraftOrReturned);

        request.MarkSubmitted(DateTimeOffset.UtcNow, WorkflowInstanceKey.From("wf-1"));
        request.EvaluateCancellation().ShouldBe(CancellationDisposition.ReleaseSubmittedReservation);

        request.MarkApproved("APPROVED");
        request.EvaluateCancellation().ShouldBe(CancellationDisposition.RefundApprovedUsage);

        request.MarkCancelled("CANCELLED");
        request.EvaluateCancellation().ShouldBe(CancellationDisposition.AlreadyCancelled);
    }

    [Fact]
    public void ApplyCalculatedSchedule_Reconciles_Added_Updated_And_Removed_Days()
    {
        LeaveRequest request = CreateDraftRequest();
        var day1 = new DateOnly(2027, 5, 3);
        var day2 = new DateOnly(2027, 5, 4);
        var day3 = new DateOnly(2027, 5, 5);

        LeaveDaysReconciliationResult first = request.ApplyCalculatedSchedule(
            [
                new CalculatedLeaveDaySpec(day1, LeaveDayPortion.FullDay, LeaveUnits.From(1m), "WORKING_DAY", null, true),
                new CalculatedLeaveDaySpec(day2, LeaveDayPortion.FullDay, LeaveUnits.From(1m), "WORKING_DAY", null, true)
            ],
            LeaveUnits.From(2m));
        first.AddedDays.Count.ShouldBe(2);
        first.RemovedDays.Count.ShouldBe(0);

        LeaveDaysReconciliationResult second = request.ApplyCalculatedSchedule(
            [
                new CalculatedLeaveDaySpec(day2, LeaveDayPortion.FirstHalf, LeaveUnits.From(0.5m), "WORKING_DAY", null, true),
                new CalculatedLeaveDaySpec(day3, LeaveDayPortion.FullDay, LeaveUnits.From(1m), "WORKING_DAY", null, true)
            ],
            LeaveUnits.From(1.5m));
        second.AddedDays.Count.ShouldBe(1);
        second.RemovedDays.Count.ShouldBe(1);
        request.TotalUnits.Value.ShouldBe(1.5m);
    }

    [Fact]
    public void EnsureSubmittable_Enforces_Attachment_Requirement()
    {
        LeaveType leaveType = LeaveType.Create(new CreateLeaveTypeSpec(
            LeaveCode.From("SICK"),
            "Sick Leave",
            null,
            new LeaveTypeCapabilities(AllowFullDay: true, RequiresAttachment: true)));

        LeaveRequest request = CreateDraftRequest();
        Should.Throw<CustomException>(() => request.EnsureSubmittable(leaveType));
    }

    private static LeaveRequest CreateDraftRequest() => LeaveRequest.CreateDraft(new LeaveRequestDraftSpec(
        LeaveRequestNo.Generate(new DateOnly(2027, 5, 3)),
        EmployeeRefId.From("EMP-1"),
        LeaveTypeId.NewV7(),
        LeaveDateRange.Create(new DateOnly(2027, 5, 3), new DateOnly(2027, 5, 5)),
        LeaveDurationSpec.Create(LeaveDayPortion.FullDay)));
}

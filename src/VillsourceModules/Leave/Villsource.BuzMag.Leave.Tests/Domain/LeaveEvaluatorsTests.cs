using Shouldly;
using Villsource.BuzMag.Leave.Contracts.Constants;
using Villsource.BuzMag.Leave.Domain.Calculation;
using Villsource.BuzMag.Leave.Domain.Identifiers;
using Villsource.BuzMag.Leave.Domain.LeaveTypes;
using Villsource.BuzMag.Leave.Domain.Specs;
using Villsource.BuzMag.Leave.Domain.ValueObjects;
using Villsource.BuzMag.Leave.Domain.Workflows;
using Villsource.BuzMag.TimeAttendance.Contracts.Constants;
using Xunit;

namespace Villsource.BuzMag.Leave.Tests.Domain;

public sealed class LeaveEvaluatorsTests
{
    [Fact]
    public void ScheduleEvaluator_Calculates_Days_Respects_Policy_And_Detects_Overlaps()
    {
        LeaveType leaveType = LeaveType.Create(new CreateLeaveTypeSpec(
            LeaveCode.From("ANNUAL"),
            "Annual",
            null,
            new LeaveTypeCapabilities(AllowFullDay: true, AllowHalfDay: true)));

        var day1 = new DateOnly(2027, 6, 1);
        var day2 = new DateOnly(2027, 6, 2);
        var day3 = new DateOnly(2027, 6, 3);

        var result = LeaveScheduleEvaluator.Evaluate(new LeaveScheduleEvaluationInput(
            EmployeeRefId.From("EMP-1"),
            leaveType,
            BlockOnUnscheduledDay: true,
            LeaveDateRange.Create(day1, day3),
            LeaveDayPortion.FirstHalf,
            RequestedHoursPerDay: null,
            AvailableBalance: 0.25m,
            ScheduleDays:
            [
                new ScheduleDaySlot(day1, EffectiveDayType.WorkingDay.Key, null),
                new ScheduleDaySlot(day2, EffectiveDayType.WeeklyOff.Key, null),
                new ScheduleDaySlot(day3, EffectiveDayType.Unscheduled.Key, null)
            ],
            ExistingActiveDays:
            [
                new ExistingLeaveDayConflictCandidate(
                    LeaveRequestNo.From("LV-20270601-AAAAAA"),
                    LeaveRequestStatus.Approved,
                    day1,
                    LeaveDayPortion.SecondHalf)
            ]));

        result.TotalUnits.Value.ShouldBe(0.5m);
        result.HasOverlap.ShouldBeFalse();
        result.HasSufficientBalance.ShouldBeFalse();
        result.RuleErrors.ShouldContain(e => e.Contains("unscheduled", StringComparison.OrdinalIgnoreCase));
    }

    [Fact]
    public void PortionOverlapEvaluator_Handles_Half_Full_And_Hour_Combinations()
    {
        LeavePortionOverlapEvaluator.PortionsOverlap(LeaveDayPortion.FirstHalf, LeaveDayPortion.SecondHalf).ShouldBeFalse();
        LeavePortionOverlapEvaluator.PortionsOverlap(LeaveDayPortion.FirstHalf, LeaveDayPortion.FirstHalf).ShouldBeTrue();
        LeavePortionOverlapEvaluator.PortionsOverlap(LeaveDayPortion.FirstHalf, LeaveDayPortion.FullDay).ShouldBeTrue();
        LeavePortionOverlapEvaluator.PortionsOverlap(LeaveDayPortion.Hours, LeaveDayPortion.SecondHalf).ShouldBeTrue();
    }

    [Fact]
    public void BindingTierEvaluator_Ranks_4_Tiers_Correctly()
    {
        LeaveTypeId typeId = LeaveTypeId.NewV7();
        BranchRefId branch = BranchRefId.From("BR-01");

        LeaveWorkflowBinding tier1 = LeaveWorkflowBinding.Create(WorkflowDefinitionKey.From("wf-global"));
        LeaveWorkflowBinding tier2 = LeaveWorkflowBinding.Create(WorkflowDefinitionKey.From("wf-branch"), branchRefId: branch);
        LeaveWorkflowBinding tier3 = LeaveWorkflowBinding.Create(WorkflowDefinitionKey.From("wf-type"), leaveTypeId: typeId);
        LeaveWorkflowBinding tier4 = LeaveWorkflowBinding.Create(WorkflowDefinitionKey.From("wf-exact"), leaveTypeId: typeId, branchRefId: branch);

        LeaveWorkflowBindingTierEvaluator.SelectBestMatch([tier1, tier2, tier3, tier4], typeId, branch)
            .ShouldBe(tier4);
        LeaveWorkflowBindingTierEvaluator.SelectBestMatch([tier1, tier2, tier3], typeId, branch)
            .ShouldBe(tier3);
        LeaveWorkflowBindingTierEvaluator.SelectBestMatch([tier1, tier2], typeId, branch)
            .ShouldBe(tier2);
        LeaveWorkflowBindingTierEvaluator.SelectBestMatch([tier1], typeId, branch)
            .ShouldBe(tier1);
    }
}

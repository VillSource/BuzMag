using System.Net;
using Finbuckle.MultiTenant;
using Finbuckle.MultiTenant.Abstractions;
using FSH.Framework.Core.Exceptions;
using FSH.Framework.Eventing.Abstractions;
using FSH.Framework.Shared.Multitenancy;
using FSH.Framework.Shared.Persistence;
using Mediator;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Options;
using NSubstitute;
using Shouldly;
using Villsource.BuzMag.Workflows.Contracts.Services;
using Villsource.BuzMag.Leave.Contracts.Constants;
using Villsource.BuzMag.Leave.Contracts.Events;
using Villsource.BuzMag.Leave.Contracts.v1.LeaveTypes;
using Villsource.BuzMag.Leave.Contracts.v1.Requests;
using Villsource.BuzMag.Leave.Contracts.v1.WorkflowBindings;
using Villsource.BuzMag.Leave.Data;
using Villsource.BuzMag.Leave.Domain.LeaveBalances;
using Villsource.BuzMag.Leave.Domain.LeaveTypes;
using Villsource.BuzMag.Leave.Domain.Requests;
using Villsource.BuzMag.Leave.Domain.Workflows;
using Villsource.BuzMag.Leave.Features.v1.LeaveTypes;
using Villsource.BuzMag.Leave.Features.v1.Requests;
using Villsource.BuzMag.Leave.Features.v1.Requests.Workflow;
using Villsource.BuzMag.Leave.Features.v1.WorkflowBindings;
using Villsource.BuzMag.Leave.Services;
using Villsource.BuzMag.Leave.Tests.Helpers;
using Villsource.BuzMag.People.Contracts.Services;
using Villsource.BuzMag.People.Contracts.Services.Dtos;
using Villsource.BuzMag.TimeAttendance.Contracts.Constants;
using Villsource.BuzMag.TimeAttendance.Contracts.v1.ScheduleResolution;
using Xunit;

namespace Villsource.BuzMag.Leave.Tests;

public sealed class LeaveEdgeCaseVerificationTests
{
    private readonly LeaveTestContextFactory _factory = new();

    [Fact]
    public async Task Case1_OfficeEmployee_AutoOff_FriToTueWithMondayHoliday_CountsTwoDays()
    {
        await using var db = _factory.CreateContext();
        const string employeeRefId = "WRK-001";
        var leaveType = LeaveType.Create("AL", "Annual Leave", allowHalfDay: true);
        await db.LeaveTypes.AddAsync(leaveType, CancellationToken.None);
        await db.LeaveBalances.AddAsync(LeaveBalance.Create(employeeRefId, leaveType.Id, 2026, entitled: 10m), CancellationToken.None);
        await db.SaveChangesAsync(CancellationToken.None);

        var start = new DateOnly(2026, 5, 1);
        var end = new DateOnly(2026, 5, 5);

        var sender = CreateScheduleSender(
        [
            Day(new DateOnly(2026, 5, 1), EffectiveDayType.WorkingDay.Key),
            Day(new DateOnly(2026, 5, 2), EffectiveDayType.WeeklyOff.Key),
            Day(new DateOnly(2026, 5, 3), EffectiveDayType.WeeklyOff.Key),
            Day(new DateOnly(2026, 5, 4), EffectiveDayType.PublicHolidayOff.Key, isPublicHoliday: true, holidayName: "Coronation Day"),
            Day(new DateOnly(2026, 5, 5), EffectiveDayType.WorkingDay.Key)
        ]);

        var calcService = new LeaveCalculationService(db, sender);
        var previewHandler = new PreviewLeaveRequestQueryHandler(db, calcService);

        var result = await previewHandler.Handle(
            new PreviewLeaveRequestQuery(employeeRefId, leaveType.ReferenceId, start, end, LeaveDayPortion.FullDay.Key),
            CancellationToken.None);

        result.TotalUnits.ShouldBe(2m);
        result.HasSufficientBalance.ShouldBeTrue();
        result.HasOverlap.ShouldBeFalse();
        result.ValidationErrors.ShouldBeEmpty();
        result.Days.Count.ShouldBe(5);
        result.Days.Where(d => d.WasCounted).Select(d => d.Date).ShouldBe([start, end]);
    }

    [Fact]
    public async Task Case2_SevenDayShiftEmployee_WorkAsScheduled_CountsHolidayWorkingDayAndSkipsWeeklyOff()
    {
        await using var db = _factory.CreateContext();
        const string employeeRefId = "WRK-002";
        const string shiftRefId = "SHF-001";
        var leaveType = LeaveType.Create("AL", "Annual Leave");
        await db.LeaveTypes.AddAsync(leaveType, CancellationToken.None);
        await db.LeaveBalances.AddAsync(LeaveBalance.Create(employeeRefId, leaveType.Id, 2026, entitled: 10m), CancellationToken.None);
        await db.SaveChangesAsync(CancellationToken.None);

        var mon = new DateOnly(2026, 5, 4);
        var tue = new DateOnly(2026, 5, 5);
        var wed = new DateOnly(2026, 5, 6);

        var sender = CreateScheduleSender(
        [
            Day(mon, EffectiveDayType.HolidayWorkingDay.Key, shiftRefId: shiftRefId, isPublicHoliday: true, holidayName: "Coronation Day"),
            Day(tue, EffectiveDayType.WeeklyOff.Key),
            Day(wed, EffectiveDayType.WorkingDay.Key, shiftRefId: shiftRefId)
        ]);

        var calcService = new LeaveCalculationService(db, sender);
        var result = await calcService.CalculateAsync(employeeRefId, leaveType.Id, mon, wed, LeaveDayPortion.FullDay, cancellationToken: CancellationToken.None);

        result.TotalUnits.ShouldBe(2m);
        result.Days.Where(d => d.WasCounted).Select(d => d.Date).ShouldBe([mon, wed]);
        result.Days.Single(d => d.Date == tue).WasCounted.ShouldBeFalse();
        result.Days.Single(d => d.Date == mon).ShiftDefinitionRefId.ShouldBe(shiftRefId);
    }

    [Fact]
    public async Task Case3_StatutoryMaternityLeave_CountsAllCalendarDaysIncludingWeekendAndHoliday()
    {
        await using var db = _factory.CreateContext();
        const string employeeRefId = "WRK-003";
        var leaveType = LeaveType.Create("MAT", "Maternity Leave", countWeeklyOffAsLeave: true, countPublicHolidayAsLeave: true);
        await db.LeaveTypes.AddAsync(leaveType, CancellationToken.None);
        await db.LeaveBalances.AddAsync(LeaveBalance.Create(employeeRefId, leaveType.Id, 2026, entitled: 98m), CancellationToken.None);
        await db.SaveChangesAsync(CancellationToken.None);

        var start = new DateOnly(2026, 5, 1);
        var end = new DateOnly(2026, 5, 5);

        var sender = CreateScheduleSender(
        [
            Day(new DateOnly(2026, 5, 1), EffectiveDayType.WorkingDay.Key),
            Day(new DateOnly(2026, 5, 2), EffectiveDayType.WeeklyOff.Key),
            Day(new DateOnly(2026, 5, 3), EffectiveDayType.WeeklyOff.Key),
            Day(new DateOnly(2026, 5, 4), EffectiveDayType.PublicHolidayOff.Key, isPublicHoliday: true),
            Day(new DateOnly(2026, 5, 5), EffectiveDayType.WorkingDay.Key)
        ]);

        var calcService = new LeaveCalculationService(db, sender);
        var result = await calcService.CalculateAsync(employeeRefId, leaveType.Id, start, end, LeaveDayPortion.FullDay, cancellationToken: CancellationToken.None);

        result.TotalUnits.ShouldBe(5m);
        result.Days.ShouldAllBe(d => d.WasCounted && d.DeductedUnits == 1m);
        result.ValidationErrors.ShouldBeEmpty();
    }

    [Fact]
    public async Task Case4_ConcurrentSubmitLeaveRequests_OnlyOneSucceeds_NeverDrivesBalanceNegative()
    {
        string dbName = $"leave-concurrency-{Guid.NewGuid():N}";
        var lockProvider = new LeaveBalanceLockProvider();
        const string employeeRefId = "WRK-CONC";
        Guid leaveTypeId;
        string req1RefId;
        string req2RefId;

        await using (var seedDb = _factory.CreateContext(dbName))
        {
            var leaveType = LeaveType.Create("AL", "Annual Leave", allowNegativeBalance: false);
            leaveTypeId = leaveType.Id;

            var req1 = LeaveRequest.CreateDraft("LV-CONC-001", employeeRefId, leaveType.Id, new DateOnly(2026, 6, 1), new DateOnly(2026, 6, 4), LeaveDayPortion.FullDay, null, LeaveUnitType.FullDay);
            var req2 = LeaveRequest.CreateDraft("LV-CONC-002", employeeRefId, leaveType.Id, new DateOnly(2026, 6, 8), new DateOnly(2026, 6, 11), LeaveDayPortion.FullDay, null, LeaveUnitType.FullDay);
            req1RefId = req1.ReferenceId;
            req2RefId = req2.ReferenceId;

            await seedDb.LeaveTypes.AddAsync(leaveType, CancellationToken.None);
            await seedDb.LeaveBalances.AddAsync(LeaveBalance.Create(employeeRefId, leaveType.Id, 2026, entitled: 5m), CancellationToken.None);
            await seedDb.LeaveWorkflowBindings.AddAsync(LeaveWorkflowBinding.Create("wf-default"), CancellationToken.None);
            await seedDb.LeaveRequests.AddRangeAsync([req1, req2], CancellationToken.None);
            await seedDb.SaveChangesAsync(CancellationToken.None);
        }

        var gateway = Substitute.For<IWorkflowExecutionService>();
        int instanceSeq = 0;
        gateway.StartWorkflowAsync(Arg.Any<StartWorkflowRequest>(), Arg.Any<CancellationToken>())
            .Returns(async call =>
            {
                await Task.Delay(50).ConfigureAwait(false);
                var reqArg = call.Arg<StartWorkflowRequest>();
                int seq = Interlocked.Increment(ref instanceSeq);
                return StartWorkflowResult.Success($"inst-{seq}", reqArg.WorkflowId, 1, reqArg.CorrelationId);
            });

        var people = CreateMockPeopleService(employeeRefId, branchRefId: null);
        var sender = CreateFourWorkingDaysSender();

        Task<LeaveSubmissionResultDto> Run(string refId) => Task.Run(async () =>
        {
            await using var db = _factory.CreateContext(dbName);
            var handler = new SubmitLeaveRequestCommandHandler(db, new LeaveCalculationService(db, sender), lockProvider, gateway, people);
            return await handler.Handle(new SubmitLeaveRequestCommand(refId, "emp-1"), CancellationToken.None).ConfigureAwait(false);
        });

        var outcomes = await Task.WhenAll(CaptureOutcomeAsync(Run(req1RefId)), CaptureOutcomeAsync(Run(req2RefId)));
        outcomes.Count(o => o.Error is null).ShouldBe(1);
        outcomes.Single(o => o.Error is not null).Error.ShouldBeOfType<CustomException>().StatusCode.ShouldBe(HttpStatusCode.Conflict);

        await using var verifyDb = _factory.CreateContext(dbName);
        var balance = await verifyDb.LeaveBalances.SingleAsync(x => x.EmployeeRefId == employeeRefId && x.LeaveTypeId == leaveTypeId, CancellationToken.None);
        balance.Pending.ShouldBe(4m);
        balance.Available.ShouldBe(1m);
    }

    [Fact]
    public async Task Case4b_DbUpdateConcurrencyException_TranslatesToConflict_AndCancelsOrphanWorkflow()
    {
        const string employeeRefId = "WRK-OPT";
        var interceptor = new ThrowConcurrencyOnceInterceptor();
        await using var db = CreateContextWithInterceptor(interceptor);

        var leaveType = LeaveType.Create("AL", "Annual Leave");
        var req = LeaveRequest.CreateDraft("LV-OPT-001", employeeRefId, leaveType.Id, new DateOnly(2026, 7, 1), new DateOnly(2026, 7, 2), LeaveDayPortion.FullDay, null, LeaveUnitType.FullDay);

        await db.LeaveTypes.AddAsync(leaveType, CancellationToken.None);
        await db.LeaveBalances.AddAsync(LeaveBalance.Create(employeeRefId, leaveType.Id, 2026, entitled: 10m), CancellationToken.None);
        await db.LeaveWorkflowBindings.AddAsync(LeaveWorkflowBinding.Create("wf-default"), CancellationToken.None);
        await db.LeaveRequests.AddAsync(req, CancellationToken.None);
        await db.SaveChangesAsync(CancellationToken.None);

        interceptor.Arm();

        var gateway = Substitute.For<IWorkflowExecutionService>();
        gateway.StartWorkflowAsync(Arg.Any<StartWorkflowRequest>(), Arg.Any<CancellationToken>())
            .Returns(call =>
            {
                var reqArg = call.Arg<StartWorkflowRequest>();
                return StartWorkflowResult.Success("inst-opt", reqArg.WorkflowId, 1, reqArg.CorrelationId);
            });

        var sender = CreateFourWorkingDaysSender();
        var people = CreateMockPeopleService(employeeRefId, branchRefId: null);
        var handler = new SubmitLeaveRequestCommandHandler(db, new LeaveCalculationService(db, sender), new LeaveBalanceLockProvider(), gateway, people);

        var ex = await Should.ThrowAsync<CustomException>(() =>
            handler.Handle(new SubmitLeaveRequestCommand(req.ReferenceId), CancellationToken.None).AsTask());

        ex.StatusCode.ShouldBe(HttpStatusCode.Conflict);
        await gateway.Received(1).CancelWorkflowAsync("inst-opt", Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Case5_FourTierBindingPrecedence_CompensatingRollback_AndStaleCallbackIdempotency()
    {
        await using var db = _factory.CreateContext();
        const string employeeRefId = "WRK-WF";
        const string branchRefId = "BR-HQ";
        const string otherBranchRefId = "BR-OTHER";
        var otherLeaveType = LeaveType.Create("SL", "Sick Leave");
        var leaveType = LeaveType.Create("AL", "Annual Leave");

        var req = LeaveRequest.CreateDraft("LV-WF-001", employeeRefId, leaveType.Id, new DateOnly(2026, 8, 3), new DateOnly(2026, 8, 4), LeaveDayPortion.FullDay, null, LeaveUnitType.FullDay, reason: "Family trip");

        await db.LeaveTypes.AddRangeAsync([leaveType, otherLeaveType], CancellationToken.None);
        await db.LeaveBalances.AddAsync(LeaveBalance.Create(employeeRefId, leaveType.Id, 2026, entitled: 10m), CancellationToken.None);
        await db.LeaveRequests.AddAsync(req, CancellationToken.None);

        var tier1 = LeaveWorkflowBinding.Create("wf-tier1-default", priority: 100);
        var tier2 = LeaveWorkflowBinding.Create("wf-tier2-branch", leaveTypeId: null, branchRefId: branchRefId, priority: 50);
        var tier3 = LeaveWorkflowBinding.Create("wf-tier3-type", leaveTypeId: leaveType.Id, branchRefId: null, priority: 25);
        var tier4 = LeaveWorkflowBinding.Create("wf-tier4-exact", leaveTypeId: leaveType.Id, branchRefId: branchRefId, priority: 1);
        var unrelated = LeaveWorkflowBinding.Create("wf-other", leaveTypeId: otherLeaveType.Id, branchRefId: otherBranchRefId, priority: 999);
        await db.LeaveWorkflowBindings.AddRangeAsync([tier1, tier2, tier3, tier4, unrelated], CancellationToken.None);
        await db.SaveChangesAsync(CancellationToken.None);

        var lockProvider = new LeaveBalanceLockProvider();
        var people = CreateMockPeopleService(employeeRefId, branchRefId);
        var sender = CreateFourWorkingDaysSender();
        var gateway = Substitute.For<IWorkflowExecutionService>();
        var eventBus = Substitute.For<IEventBus>();

        var submitHandler = new SubmitLeaveRequestCommandHandler(db, new LeaveCalculationService(db, sender), lockProvider, gateway, people);

        gateway.StartWorkflowAsync(Arg.Any<StartWorkflowRequest>(), Arg.Any<CancellationToken>())
            .Returns(StartWorkflowResult.Failure("Elsa offline"));

        (await Should.ThrowAsync<CustomException>(() =>
            submitHandler.Handle(new SubmitLeaveRequestCommand(req.ReferenceId, "actor-1"), CancellationToken.None).AsTask()))
            .StatusCode.ShouldBe(HttpStatusCode.BadGateway);

        await gateway.Received(1).StartWorkflowAsync(
            Arg.Is<StartWorkflowRequest>(r =>
                r.WorkflowId == "wf-tier4-exact" &&
                r.CorrelationId == $"leave:{req.ReferenceId}:1" &&
                r.SourceName == LeaveModuleConstants.ModuleName &&
                r.ObjectType == LeaveModuleConstants.LeaveRequestDocumentTypeCode),
            Arg.Any<CancellationToken>());

        var balanceAfterFail = await db.LeaveBalances.SingleAsync(x => x.EmployeeRefId == employeeRefId, CancellationToken.None);
        balanceAfterFail.Pending.ShouldBe(0m);
        balanceAfterFail.Available.ShouldBe(10m);

        tier4.Deactivate();
        await db.SaveChangesAsync(CancellationToken.None);
        gateway.ClearReceivedCalls();
        gateway.StartWorkflowAsync(Arg.Any<StartWorkflowRequest>(), Arg.Any<CancellationToken>())
            .Returns(call =>
            {
                var reqArg = call.Arg<StartWorkflowRequest>();
                return StartWorkflowResult.Success("inst-1", reqArg.WorkflowId, 3, reqArg.CorrelationId);
            });

        var attempt2 = await submitHandler.Handle(new SubmitLeaveRequestCommand(req.ReferenceId, "actor-1"), CancellationToken.None);
        attempt2.AttemptNumber.ShouldBe(2);
        attempt2.WorkflowDefinitionId.ShouldBe("wf-tier3-type");

        var returnRes = await new ReturnLeaveRequestCommandHandler(db, lockProvider)
            .Handle(new ReturnLeaveRequestCommand(req.ReferenceId, "inst-1", "mgr-1", "Need cert"), CancellationToken.None);
        returnRes.Applied.ShouldBeTrue();

        tier3.Deactivate();
        await db.SaveChangesAsync(CancellationToken.None);
        gateway.StartWorkflowAsync(Arg.Any<StartWorkflowRequest>(), Arg.Any<CancellationToken>())
            .Returns(call =>
            {
                var reqArg = call.Arg<StartWorkflowRequest>();
                return StartWorkflowResult.Success("inst-2", reqArg.WorkflowId, 4, reqArg.CorrelationId);
            });

        var attempt3 = await submitHandler.Handle(new SubmitLeaveRequestCommand(req.ReferenceId, "actor-1"), CancellationToken.None);
        attempt3.AttemptNumber.ShouldBe(3);
        attempt3.WorkflowDefinitionId.ShouldBe("wf-tier2-branch");

        var approveHandler = new ApproveLeaveRequestCommandHandler(db, lockProvider, eventBus);
        (await approveHandler.Handle(new ApproveLeaveRequestCommand(req.ReferenceId, "inst-1", "mgr-1"), CancellationToken.None)).Applied.ShouldBeFalse();
        (await approveHandler.Handle(new ApproveLeaveRequestCommand(req.ReferenceId, "inst-2", "mgr-1", "OK"), CancellationToken.None)).Applied.ShouldBeTrue();

        await eventBus.Received(1).PublishAsync(
            Arg.Is<LeaveRequestApprovedIntegrationEvent>(e =>
                e.LeaveRequestRefId == req.ReferenceId && e.EmployeeRefId == employeeRefId && e.LeaveTypeRefId == leaveType.ReferenceId && e.TotalUnits == 2m),
            Arg.Any<CancellationToken>());

        eventBus.ClearReceivedCalls();
        (await approveHandler.Handle(new ApproveLeaveRequestCommand(req.ReferenceId, "inst-2", "mgr-1"), CancellationToken.None)).Applied.ShouldBeFalse();
        await eventBus.DidNotReceive().PublishAsync(Arg.Any<IIntegrationEvent>(), Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task HalfDayOverlap_AllowsFirstPlusSecondHalf_BlocksDuplicateFirstHalf()
    {
        await using var db = _factory.CreateContext();
        const string employeeRefId = "WRK-HD";
        var date = new DateOnly(2026, 9, 1);

        var leaveType = LeaveType.Create("AL", "Annual Leave", allowHalfDay: true);
        var existingReq = LeaveRequest.CreateDraft("LV-HD-001", employeeRefId, leaveType.Id, date, date, LeaveDayPortion.FirstHalf, null, LeaveUnitType.HalfDay);
        existingReq.ReplaceDays([LeaveRequestDay.Create(existingReq.Id, date, LeaveDayPortion.FirstHalf, 0.5m, EffectiveDayType.WorkingDay.Key, null, true)], 0.5m);
        existingReq.MarkSubmitted(DateTimeOffset.UtcNow, "inst-hd-1");

        await db.LeaveTypes.AddAsync(leaveType, CancellationToken.None);
        await db.LeaveBalances.AddAsync(LeaveBalance.Create(employeeRefId, leaveType.Id, 2026, entitled: 10m), CancellationToken.None);
        await db.LeaveRequests.AddAsync(existingReq, CancellationToken.None);
        await db.SaveChangesAsync(CancellationToken.None);

        var sender = CreateScheduleSender([Day(date, EffectiveDayType.WorkingDay.Key)]);
        var calcService = new LeaveCalculationService(db, sender);

        (await calcService.CalculateAsync(employeeRefId, leaveType.Id, date, date, LeaveDayPortion.SecondHalf, cancellationToken: CancellationToken.None)).HasOverlap.ShouldBeFalse();
        (await calcService.CalculateAsync(employeeRefId, leaveType.Id, date, date, LeaveDayPortion.FirstHalf, cancellationToken: CancellationToken.None)).HasOverlap.ShouldBeTrue();
    }

    [Fact]
    public async Task CancelApprovedLeaveRequest_RefundsUsedBalance_PublishesEvent_AndCancelsWorkflow()
    {
        await using var db = _factory.CreateContext();
        const string employeeRefId = "WRK-CAN";
        var leaveType = LeaveType.Create("AL", "Annual Leave");
        var balance = LeaveBalance.Create(employeeRefId, leaveType.Id, 2026, entitled: 10m);
        balance.Reserve(3m, allowNegative: false);
        balance.Commit(3m);

        var req = LeaveRequest.CreateDraft("LV-CAN-001", employeeRefId, leaveType.Id, new DateOnly(2026, 10, 1), new DateOnly(2026, 10, 3), LeaveDayPortion.FullDay, null, LeaveUnitType.FullDay);
        req.ReplaceDays([], 3m);
        req.MarkSubmitted(DateTimeOffset.UtcNow, "inst-cancel-1");
        req.MarkApproved("APPROVED");

        await db.LeaveTypes.AddAsync(leaveType, CancellationToken.None);
        await db.LeaveBalances.AddAsync(balance, CancellationToken.None);
        await db.LeaveRequests.AddAsync(req, CancellationToken.None);
        await db.SaveChangesAsync(CancellationToken.None);

        var gateway = Substitute.For<IWorkflowExecutionService>();
        gateway.CancelWorkflowAsync("inst-cancel-1", Arg.Any<CancellationToken>()).Returns(true);
        var eventBus = Substitute.For<IEventBus>();

        var result = await new CancelLeaveRequestCommandHandler(db, new LeaveBalanceLockProvider(), gateway, eventBus)
            .Handle(new CancelLeaveRequestCommand(req.ReferenceId, "emp-1", "Plans changed"), CancellationToken.None);

        result.Applied.ShouldBeTrue();
        result.Status.ShouldBe(LeaveRequestStatus.Cancelled.Key);

        var updatedBalance = await db.LeaveBalances.SingleAsync(x => x.Id == balance.Id, CancellationToken.None);
        updatedBalance.Used.ShouldBe(0m);
        updatedBalance.Available.ShouldBe(10m);

        await gateway.Received(1).CancelWorkflowAsync("inst-cancel-1", Arg.Any<CancellationToken>());
        await eventBus.Received(1).PublishAsync(
            Arg.Is<LeaveRequestCancelledIntegrationEvent>(e => e.LeaveRequestRefId == req.ReferenceId && e.EmployeeRefId == employeeRefId),
            Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task WorkflowValidators_RejectInvalidCommands()
    {
        (await new SubmitLeaveRequestCommandValidator().ValidateAsync(new SubmitLeaveRequestCommand(""), CancellationToken.None)).IsValid.ShouldBeFalse();
        (await new ApproveLeaveRequestCommandValidator().ValidateAsync(new ApproveLeaveRequestCommand("LV-REQ-001", ""), CancellationToken.None)).IsValid.ShouldBeFalse();
        (await new PreviewLeaveRequestQueryValidator().ValidateAsync(new PreviewLeaveRequestQuery("EMP-001", "LT-001", new DateOnly(2026, 5, 5), new DateOnly(2026, 5, 1), "INVALID"), CancellationToken.None)).IsValid.ShouldBeFalse();
    }

    [Fact]
    public async Task ConcurrentSubmitSameRequest_OnlyOneSucceeds_ReservesAndDispatchesOnce()
    {
        string dbName = $"leave-double-submit-{Guid.NewGuid():N}";
        var lockProvider = new LeaveBalanceLockProvider();
        const string employeeRefId = "WRK-DBL";
        string reqRefId;

        await using (var seedDb = _factory.CreateContext(dbName))
        {
            var leaveType = LeaveType.Create("AL", "Annual Leave");
            var req = LeaveRequest.CreateDraft("LV-DBL-001", employeeRefId, leaveType.Id, new DateOnly(2026, 6, 1), new DateOnly(2026, 6, 2), LeaveDayPortion.FullDay, null, LeaveUnitType.FullDay);
            reqRefId = req.ReferenceId;

            await seedDb.LeaveTypes.AddAsync(leaveType, CancellationToken.None);
            await seedDb.LeaveBalances.AddAsync(LeaveBalance.Create(employeeRefId, leaveType.Id, 2026, entitled: 10m), CancellationToken.None);
            await seedDb.LeaveWorkflowBindings.AddAsync(LeaveWorkflowBinding.Create("wf-default"), CancellationToken.None);
            await seedDb.LeaveRequests.AddAsync(req, CancellationToken.None);
            await seedDb.SaveChangesAsync(CancellationToken.None);
        }

        var gateway = Substitute.For<IWorkflowExecutionService>();
        int dispatchCount = 0;
        gateway.StartWorkflowAsync(Arg.Any<StartWorkflowRequest>(), Arg.Any<CancellationToken>())
            .Returns(async call =>
            {
                await Task.Delay(40).ConfigureAwait(false);
                var reqArg = call.Arg<StartWorkflowRequest>();
                int seq = Interlocked.Increment(ref dispatchCount);
                return StartWorkflowResult.Success($"inst-dbl-{seq}", reqArg.WorkflowId, 1, reqArg.CorrelationId);
            });

        var people = CreateMockPeopleService(employeeRefId, branchRefId: null);
        var sender = CreateFourWorkingDaysSender();

        Task<LeaveSubmissionResultDto> RunSubmit() => Task.Run(async () =>
        {
            await using var db = _factory.CreateContext(dbName);
            var handler = new SubmitLeaveRequestCommandHandler(db, new LeaveCalculationService(db, sender), lockProvider, gateway, people);
            return await handler.Handle(new SubmitLeaveRequestCommand(reqRefId, "emp-1"), CancellationToken.None).ConfigureAwait(false);
        });

        var outcomes = await Task.WhenAll(CaptureOutcomeAsync(RunSubmit()), CaptureOutcomeAsync(RunSubmit()));
        outcomes.Count(o => o.Error is null).ShouldBe(1);
        outcomes.Single(o => o.Error is not null).Error.ShouldBeOfType<CustomException>().StatusCode.ShouldBe(HttpStatusCode.Conflict);
        dispatchCount.ShouldBe(1);

        await using var verifyDb = _factory.CreateContext(dbName);
        var balance = await verifyDb.LeaveBalances.SingleAsync(x => x.EmployeeRefId == employeeRefId, CancellationToken.None);
        balance.Pending.ShouldBe(2m);
        balance.Available.ShouldBe(8m);
    }

    [Fact]
    public async Task ConcurrentApproveCallback_AppliesOnce_AndNeverDoubleCommitsBalance()
    {
        string dbName = $"leave-double-approve-{Guid.NewGuid():N}";
        var lockProvider = new LeaveBalanceLockProvider();
        const string employeeRefId = "WRK-APP";
        string reqRefId;

        await using (var seedDb = _factory.CreateContext(dbName))
        {
            var leaveType = LeaveType.Create("AL", "Annual Leave");
            var balance = LeaveBalance.Create(employeeRefId, leaveType.Id, 2026, entitled: 10m);
            balance.Reserve(2m, allowNegative: false);

            var req = LeaveRequest.CreateDraft("LV-APP-001", employeeRefId, leaveType.Id, new DateOnly(2026, 6, 1), new DateOnly(2026, 6, 2), LeaveDayPortion.FullDay, null, LeaveUnitType.FullDay);
            req.ReplaceDays([], 2m);
            req.MarkSubmitted(DateTimeOffset.UtcNow, "inst-app-1");
            reqRefId = req.ReferenceId;

            await seedDb.LeaveTypes.AddAsync(leaveType, CancellationToken.None);
            await seedDb.LeaveBalances.AddAsync(balance, CancellationToken.None);
            await seedDb.LeaveRequests.AddAsync(req, CancellationToken.None);
            await seedDb.SaveChangesAsync(CancellationToken.None);
        }

        var eventBus = Substitute.For<IEventBus>();
        Task<LeaveOutcomeResultDto> RunApprove() => Task.Run(async () =>
        {
            await using var db = _factory.CreateContext(dbName);
            return await new ApproveLeaveRequestCommandHandler(db, lockProvider, eventBus)
                .Handle(new ApproveLeaveRequestCommand(reqRefId, "inst-app-1", "mgr-1"), CancellationToken.None).ConfigureAwait(false);
        });

        var results = await Task.WhenAll(RunApprove(), RunApprove());
        results.Count(r => r.Applied).ShouldBe(1);
        results.Count(r => !r.Applied).ShouldBe(1);

        await using var verifyDb = _factory.CreateContext(dbName);
        var verifiedBalance = await verifyDb.LeaveBalances.SingleAsync(x => x.EmployeeRefId == employeeRefId, CancellationToken.None);
        verifiedBalance.Used.ShouldBe(2m);
        verifiedBalance.Pending.ShouldBe(0m);
        verifiedBalance.Available.ShouldBe(8m);
        await eventBus.Received(1).PublishAsync(Arg.Any<LeaveRequestApprovedIntegrationEvent>(), Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task ResubmitReturnedRequest_SameDates_UpdatesExistingDaysInPlace()
    {
        await using var db = _factory.CreateContext();
        const string employeeRefId = "WRK-RESUB";
        var leaveType = LeaveType.Create("AL", "Annual Leave");
        var req = LeaveRequest.CreateDraft("LV-RESUB-001", employeeRefId, leaveType.Id, new DateOnly(2026, 8, 10), new DateOnly(2026, 8, 11), LeaveDayPortion.FullDay, null, LeaveUnitType.FullDay);

        await db.LeaveTypes.AddAsync(leaveType, CancellationToken.None);
        await db.LeaveBalances.AddAsync(LeaveBalance.Create(employeeRefId, leaveType.Id, 2026, entitled: 10m), CancellationToken.None);
        await db.LeaveWorkflowBindings.AddAsync(LeaveWorkflowBinding.Create("wf-default"), CancellationToken.None);
        await db.LeaveRequests.AddAsync(req, CancellationToken.None);
        await db.SaveChangesAsync(CancellationToken.None);

        var lockProvider = new LeaveBalanceLockProvider();
        var people = CreateMockPeopleService(employeeRefId, branchRefId: null);
        var sender = CreateFourWorkingDaysSender();
        var gateway = Substitute.For<IWorkflowExecutionService>();
        gateway.StartWorkflowAsync(Arg.Any<StartWorkflowRequest>(), Arg.Any<CancellationToken>())
            .Returns(
                StartWorkflowResult.Success("inst-r1", "wf-default", 1, "corr-1"),
                StartWorkflowResult.Success("inst-r2", "wf-default", 1, "corr-2"));

        var submitHandler = new SubmitLeaveRequestCommandHandler(db, new LeaveCalculationService(db, sender), lockProvider, gateway, people);

        await submitHandler.Handle(new SubmitLeaveRequestCommand(req.ReferenceId, "emp-1"), CancellationToken.None);
        var originalDayIds = await db.LeaveRequestDays.Where(d => d.LeaveRequestId == req.Id).OrderBy(d => d.LeaveDate).Select(d => d.Id).ToListAsync(CancellationToken.None);
        originalDayIds.Count.ShouldBe(2);

        await new ReturnLeaveRequestCommandHandler(db, lockProvider).Handle(new ReturnLeaveRequestCommand(req.ReferenceId, "inst-r1", "mgr-1", "Revise"), CancellationToken.None);
        await submitHandler.Handle(new SubmitLeaveRequestCommand(req.ReferenceId, "emp-1"), CancellationToken.None);
        var resubmittedDayIds = await db.LeaveRequestDays.Where(d => d.LeaveRequestId == req.Id).OrderBy(d => d.LeaveDate).Select(d => d.Id).ToListAsync(CancellationToken.None);

        resubmittedDayIds.ShouldBe(originalDayIds);
    }

    [Fact]
    public async Task SearchWithUnknownExternalRefIds_ReturnsEmptyPage_AndDeleteReferencedLeaveTypeReturnsConflict()
    {
        await using var db = _factory.CreateContext();
        const string employeeRefId = "WRK-SRCH";
        var leaveType = LeaveType.Create("AL", "Annual Leave");
        var req = LeaveRequest.CreateDraft("LV-SRCH-001", employeeRefId, leaveType.Id, new DateOnly(2026, 9, 1), new DateOnly(2026, 9, 2), LeaveDayPortion.FullDay, null, LeaveUnitType.FullDay);

        await db.LeaveTypes.AddAsync(leaveType, CancellationToken.None);
        await db.LeaveRequests.AddAsync(req, CancellationToken.None);
        await db.SaveChangesAsync(CancellationToken.None);

        var reqSearch = await new SearchLeaveRequestsQueryHandler(db).Handle(new SearchLeaveRequestsQuery(EmployeeRefId: "WRK-DOES-NOT-EXIST"), CancellationToken.None);
        reqSearch.TotalCount.ShouldBe(0);
        reqSearch.Items.ShouldBeEmpty();

        var bindingSearch = await new SearchLeaveWorkflowBindingsQueryHandler(db).Handle(new SearchLeaveWorkflowBindingsQuery(BranchRefId: "BR-DOES-NOT-EXIST"), CancellationToken.None);
        bindingSearch.TotalCount.ShouldBe(0);
        bindingSearch.Items.ShouldBeEmpty();

        (await Should.ThrowAsync<CustomException>(() =>
            new DeleteLeaveTypeCommandHandler(db).Handle(new DeleteLeaveTypeCommand(leaveType.ReferenceId), CancellationToken.None).AsTask()))
            .StatusCode.ShouldBe(HttpStatusCode.Conflict);
    }

    private static EffectiveDayScheduleDto Day(DateOnly date, string dayType, string? shiftRefId = null, bool isPublicHoliday = false, string? holidayName = null) =>
        new(
            date,
            dayType,
            shiftRefId,
            shiftRefId is not null ? new TimeOnly(9, 0) : null,
            shiftRefId is not null ? new TimeOnly(18, 0) : null,
            null,
            null,
            false,
            shiftRefId is not null ? 480 : 0,
            isPublicHoliday,
            holidayName,
            ScheduleResolutionSource.SchedulePattern.Key);

    private static ISender CreateScheduleSender(IReadOnlyList<EffectiveDayScheduleDto> days)
    {
        var sender = Substitute.For<ISender>();
#pragma warning disable CA2012
        sender.Send(Arg.Any<ResolveEmployeeScheduleQuery>(), Arg.Any<CancellationToken>())
            .Returns(_ => ValueTask.FromResult(days));
#pragma warning restore CA2012
        return sender;
    }

    private static ISender CreateFourWorkingDaysSender()
    {
        var sender = Substitute.For<ISender>();
#pragma warning disable CA2012
        sender.Send(Arg.Any<ResolveEmployeeScheduleQuery>(), Arg.Any<CancellationToken>())
            .Returns(call =>
            {
                var q = call.Arg<ResolveEmployeeScheduleQuery>();
                var days = new List<EffectiveDayScheduleDto>();
                for (var d = q.FromDate; d <= q.ToDate; d = d.AddDays(1))
                {
                    days.Add(Day(d, EffectiveDayType.WorkingDay.Key));
                }

                return ValueTask.FromResult<IReadOnlyList<EffectiveDayScheduleDto>>(days);
            });
#pragma warning restore CA2012
        return sender;
    }

    private static IPeopleDirectoryService CreateMockPeopleService(string employeeRefId, string? branchRefId)
    {
        var context = new WorkerScheduleContextDto(
            employeeRefId,
            "PER-001",
            "user-1",
            "EMP001",
            "Jane Doe",
            "Jane Doe",
            "LE-001",
            branchRefId,
            "OU-001",
            "POS-001",
            new DateTimeOffset(2024, 1, 1, 0, 0, 0, TimeSpan.Zero),
            true);

        var people = Substitute.For<IPeopleDirectoryService>();
        people.GetWorkerScheduleContextByRefIdAsync(employeeRefId, Arg.Any<DateTimeOffset?>(), Arg.Any<CancellationToken>())
            .Returns(context);
        people.ResolveEffectiveManagerAsync(Arg.Any<string>(), Arg.Any<string?>(), Arg.Any<string?>(), Arg.Any<bool>(), Arg.Any<bool>(), Arg.Any<DateTimeOffset?>(), Arg.Any<CancellationToken>())
            .Returns((ResolvedHumanApproverDto?)null);

        return people;
    }

    private static async Task<(LeaveSubmissionResultDto? Result, Exception? Error)> CaptureOutcomeAsync(Task<LeaveSubmissionResultDto> task)
    {
        try
        {
            return (await task.ConfigureAwait(false), null);
        }
#pragma warning disable CA1031
        catch (Exception ex)
        {
            return (null, ex);
        }
#pragma warning restore CA1031
    }

    private static LeaveDbContext CreateContextWithInterceptor(IInterceptor interceptor)
    {
        var tenantAccessor = new MultiTenantContextAccessorImpl();
        var options = new DbContextOptionsBuilder<LeaveDbContext>()
            .UseInMemoryDatabase($"leave-opt-{Guid.NewGuid():N}")
            .AddInterceptors(interceptor)
            .Options;

        var settings = Options.Create(new DatabaseOptions());
        var environment = Substitute.For<IHostEnvironment>();
        environment.EnvironmentName.Returns("Development");

        return new LeaveDbContext(tenantAccessor, options, settings, environment);
    }

    private sealed class MultiTenantContextAccessorImpl : IMultiTenantContextAccessor<AppTenantInfo>
    {
        private readonly IMultiTenantContext<AppTenantInfo> _context =
            new MultiTenantContext<AppTenantInfo>(new AppTenantInfo("tenant-leave", "tenant-leave"));

        public IMultiTenantContext<AppTenantInfo> MultiTenantContext => _context;

        IMultiTenantContext IMultiTenantContextAccessor.MultiTenantContext => _context;
    }

    private sealed class ThrowConcurrencyOnceInterceptor : SaveChangesInterceptor
    {
        private int _armed;

        public void Arm() => Interlocked.Exchange(ref _armed, 1);

        public override ValueTask<InterceptionResult<int>> SavingChangesAsync(
            DbContextEventData eventData,
            InterceptionResult<int> result,
            CancellationToken cancellationToken = default)
        {
            if (Interlocked.Exchange(ref _armed, 0) == 1)
            {
                throw new DbUpdateConcurrencyException("Simulated concurrency conflict.");
            }

            return base.SavingChangesAsync(eventData, result, cancellationToken);
        }
    }
}

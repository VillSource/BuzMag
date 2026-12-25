using FSH.Framework.Core.Exceptions;
using Shouldly;
using Villsource.BuzMag.Leave.Contracts.Constants;
using Villsource.BuzMag.Leave.Contracts.v1.LeaveBalances;
using Villsource.BuzMag.Leave.Contracts.v1.LeavePolicies;
using Villsource.BuzMag.Leave.Contracts.v1.LeaveTypes;
using Villsource.BuzMag.Leave.Contracts.v1.Requests;
using Villsource.BuzMag.Leave.Domain.LeaveBalances;
using Villsource.BuzMag.Leave.Features.v1.LeaveBalances;
using Villsource.BuzMag.Leave.Features.v1.LeavePolicies;
using Villsource.BuzMag.Leave.Features.v1.LeaveTypes;
using Villsource.BuzMag.Leave.Features.v1.Requests;
using Villsource.BuzMag.Leave.Tests.Helpers;
using Xunit;

namespace Villsource.BuzMag.Leave.Tests;

public sealed class LeaveDomainAndCrudTests
{
    private readonly LeaveTestContextFactory _factory = new();

    [Fact]
    public void LeaveBalance_ReserveCommitReleaseAndRestore_WorkCorrectly()
    {
        var balance = LeaveBalance.Create("WRK-BAL-001", Guid.NewGuid(), 2026, entitled: 10m, carriedOver: 2m);
        balance.Available.ShouldBe(12m);
        balance.Version.ShouldBe(1L);

        balance.Reserve(3m, allowNegative: false);
        balance.Pending.ShouldBe(3m);
        balance.Available.ShouldBe(9m);
        balance.Version.ShouldBe(2L);

        var savedUsed = balance.Used;
        var savedPending = balance.Pending;
        var savedVersion = balance.Version;

        balance.Commit(3m);
        balance.Used.ShouldBe(3m);
        balance.Pending.ShouldBe(0m);
        balance.Available.ShouldBe(9m);
        balance.Version.ShouldBe(3L);

        balance.RestoreSnapshot(savedUsed, savedPending, savedVersion);
        balance.Used.ShouldBe(0m);
        balance.Pending.ShouldBe(3m);
        balance.Version.ShouldBe(2L);

        balance.Release(3m);
        balance.Pending.ShouldBe(0m);
        balance.Available.ShouldBe(12m);
    }

    [Fact]
    public void LeaveBalance_ReserveMoreThanAvailable_ThrowsWhenNegativeDisallowed()
    {
        var balance = LeaveBalance.Create("WRK-BAL-002", Guid.NewGuid(), 2026, entitled: 1m);

        Should.Throw<CustomException>(() => balance.Reserve(2m, allowNegative: false));
    }

    [Fact]
    public async Task LeaveType_CreateAndSearch_RoundTrips()
    {
        await using var db = _factory.CreateContext();
        var create = new CreateLeaveTypeCommandHandler(db);
        var refId = await create.Handle(
            new CreateLeaveTypeCommand("annual", "Annual Leave", AllowHalfDay: true),
            CancellationToken.None);

        var get = new GetLeaveTypeByRefIdQueryHandler(db);
        var dto = await get.Handle(new GetLeaveTypeByRefIdQuery(refId), CancellationToken.None);
        dto.RefId.ShouldBe(refId);
        dto.Code.ShouldBe("ANNUAL");
        dto.AllowHalfDay.ShouldBeTrue();

        var search = new SearchLeaveTypesQueryHandler(db);
        var page = await search.Handle(new SearchLeaveTypesQuery(Keyword: "ann"), CancellationToken.None);
        page.TotalCount.ShouldBe(1);
    }

    [Fact]
    public async Task LeavePolicy_CreateAndReplaceRules_PersistsRules()
    {
        await using var db = _factory.CreateContext();
        var typeRefId = await new CreateLeaveTypeCommandHandler(db)
            .Handle(new CreateLeaveTypeCommand("AL", "Annual"), CancellationToken.None);

        var policyRefId = await new CreateLeavePolicyCommandHandler(db).Handle(
            new CreateLeavePolicyCommand(
                typeRefId,
                "AL-STD",
                "Standard Policy",
                AccrualType.UpfrontYearly.Key,
                MaxCarryOverDays: 5m,
                CarryOverExpiryMonths: 3,
                EntitlementRules: [new LeaveEntitlementRuleInput(0, 11, 6m)]),
            CancellationToken.None);

        await new ReplaceEntitlementRulesCommandHandler(db).Handle(
            new ReplaceEntitlementRulesCommand(
                policyRefId,
                [new LeaveEntitlementRuleInput(0, 11, 7m), new LeaveEntitlementRuleInput(12, null, 12m)]),
            CancellationToken.None);

        var dto = await new GetLeavePolicyByRefIdQueryHandler(db)
            .Handle(new GetLeavePolicyByRefIdQuery(policyRefId), CancellationToken.None);

        dto.RefId.ShouldBe(policyRefId);
        dto.EntitlementRules.Count.ShouldBe(2);
        dto.EntitlementRules[0].EntitlementUnits.ShouldBe(7m);
    }

    [Fact]
    public async Task LeaveBalance_AccrueAndAdjust_WritesLedgerEntries()
    {
        await using var db = _factory.CreateContext();
        const string employeeRefId = "WRK-SL-001";
        var typeRefId = await new CreateLeaveTypeCommandHandler(db)
            .Handle(new CreateLeaveTypeCommand("SL", "Sick"), CancellationToken.None);

        var accrued = await new AccrueLeaveBalanceCommandHandler(db).Handle(
            new AccrueLeaveBalanceCommand(employeeRefId, typeRefId, 2026, Units: 10m, CarryOverUnits: 2m, Remark: "Init"),
            CancellationToken.None);

        accrued.Available.ShouldBe(12m);

        var adjusted = await new AdjustLeaveBalanceCommandHandler(db).Handle(
            new AdjustLeaveBalanceCommand(employeeRefId, typeRefId, 2026, DeltaUnits: -1.5m, Remark: "Correction"),
            CancellationToken.None);

        adjusted.Available.ShouldBe(10.5m);

        var ledger = await new GetLeaveLedgerEntriesQueryHandler(db)
            .Handle(new GetLeaveLedgerEntriesQuery(accrued.RefId), CancellationToken.None);

        ledger.TotalCount.ShouldBe(3);
    }

    [Fact]
    public async Task LeaveRequest_CreateAndUpdateDraft_Works()
    {
        await using var db = _factory.CreateContext();
        const string employeeRefId = "WRK-PL-001";
        var typeRefId = await new CreateLeaveTypeCommandHandler(db)
            .Handle(new CreateLeaveTypeCommand("PL", "Personal", AllowHalfDay: true), CancellationToken.None);

        var refId = await new CreateLeaveRequestDraftCommandHandler(db).Handle(
            new CreateLeaveRequestDraftCommand(
                employeeRefId,
                typeRefId,
                new DateOnly(2026, 5, 4),
                new DateOnly(2026, 5, 5),
                LeaveDayPortion.FullDay.Key,
                Reason: "Errand",
                AttachmentRefs: ["ref-1"]),
            CancellationToken.None);

        await new UpdateLeaveRequestDraftCommandHandler(db).Handle(
            new UpdateLeaveRequestDraftCommand(
                refId,
                typeRefId,
                new DateOnly(2026, 5, 4),
                new DateOnly(2026, 5, 4),
                LeaveDayPortion.FirstHalf.Key,
                RequestedHoursPerDay: null,
                Reason: "Morning errand",
                AttachmentRefs: ["ref-2"]),
            CancellationToken.None);

        var dto = await new GetLeaveRequestByRefIdQueryHandler(db)
            .Handle(new GetLeaveRequestByRefIdQuery(refId), CancellationToken.None);

        dto.RefId.ShouldBe(refId);
        dto.EmployeeRefId.ShouldBe(employeeRefId);
        dto.Status.ShouldBe(LeaveRequestStatus.Draft.Key);
        dto.UnitType.ShouldBe(LeaveUnitType.HalfDay.Key);
        dto.Portion.ShouldBe(LeaveDayPortion.FirstHalf.Key);
        dto.AttachmentRefs.ShouldBe(["ref-2"]);
    }
}

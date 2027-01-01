using FSH.Framework.Core.Exceptions;
using Shouldly;
using Villsource.BuzMag.Leave.Contracts.Constants;
using Villsource.BuzMag.Leave.Domain.Identifiers;
using Villsource.BuzMag.Leave.Domain.LeaveBalances;
using Villsource.BuzMag.Leave.Domain.ValueObjects;
using Xunit;

namespace Villsource.BuzMag.Leave.Tests.Domain;

public sealed class LeaveBalanceTests
{
    [Fact]
    public void Accrue_Reserve_Commit_And_Refund_Pair_Ledger_Entries_Accurately()
    {
        var balance = LeaveBalance.Create(EmployeeRefId.From("EMP-1"), LeaveTypeId.NewV7(), PolicyYear.From(2027));
        var reqId = LeaveRequestId.NewV7();
        var reqNo = LeaveRequestNo.Generate(new DateOnly(2027, 1, 10));
        DateTimeOffset now = DateTimeOffset.UtcNow;

        LeaveLedgerEntry accrual = balance.Accrue(LeaveUnits.From(10m), "Initial");
        accrual.TransactionType.ShouldBe(LeaveLedgerTransactionType.Accrual);
        balance.Available.ShouldBe(10m);

        LeaveLedgerEntry reserve = balance.Reserve(LeaveUnits.From(3m), false, reqId, reqNo, "u1", now);
        reserve.TransactionType.ShouldBe(LeaveLedgerTransactionType.Reserve);
        balance.Pending.Value.ShouldBe(3m);
        balance.Available.ShouldBe(7m);

        LeaveLedgerEntry commit = balance.Commit(LeaveUnits.From(3m), reqId, reqNo, null, "mgr", now);
        commit.TransactionType.ShouldBe(LeaveLedgerTransactionType.Commit);
        balance.Pending.Value.ShouldBe(0m);
        balance.Used.Value.ShouldBe(3m);
        balance.Available.ShouldBe(7m);

        LeaveLedgerEntry refund = balance.RefundUsed(LeaveUnits.From(3m), reqId, reqNo, "Cancelled", "u1", now);
        refund.TransactionType.ShouldBe(LeaveLedgerTransactionType.Release);
        balance.Used.Value.ShouldBe(0m);
        balance.Available.ShouldBe(10m);
    }

    [Fact]
    public void Reserve_And_Adjust_Enforce_Negative_Balance_Policy()
    {
        var balance = LeaveBalance.Create(EmployeeRefId.From("EMP-2"), LeaveTypeId.NewV7(), PolicyYear.From(2027));
        balance.Accrue(LeaveUnits.From(2m), "Small grant");

        Should.Throw<CustomException>(() => balance.Reserve(
            LeaveUnits.From(5m),
            allowNegative: false,
            LeaveRequestId.NewV7(),
            LeaveRequestNo.Generate(new DateOnly(2027, 3, 1)),
            "u1",
            DateTimeOffset.UtcNow));

        LeaveLedgerEntry? allowed = balance.Adjust(SignedLeaveUnits.From(-5m), allowNegative: true, "Override");
        allowed.ShouldNotBeNull();
        balance.Available.ShouldBe(-3m);
    }

    [Fact]
    public void Snapshot_Restores_Used_Pending_And_Version()
    {
        var balance = LeaveBalance.Create(EmployeeRefId.From("EMP-3"), LeaveTypeId.NewV7(), PolicyYear.From(2027));
        balance.Accrue(LeaveUnits.From(10m), "Init");
        LeaveBalanceSnapshot snapshot = balance.CaptureSnapshot();

        balance.Reserve(LeaveUnits.From(4m), false, LeaveRequestId.NewV7(), LeaveRequestNo.Generate(new DateOnly(2027, 4, 1)), null, DateTimeOffset.UtcNow);
        balance.Pending.Value.ShouldBe(4m);

        balance.RestoreSnapshot(snapshot);
        balance.Pending.Value.ShouldBe(0m);
        balance.Used.Value.ShouldBe(0m);
        balance.Version.ShouldBe(snapshot.Version);
    }
}

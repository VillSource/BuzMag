using System.Net;
using FSH.Framework.Core.Domain;
using FSH.Framework.Core.Exceptions;
using Villsource.BuzMag.Leave.Contracts.Constants;
using Villsource.BuzMag.Leave.Domain.Identifiers;
using Villsource.BuzMag.Leave.Domain.ValueObjects;

namespace Villsource.BuzMag.Leave.Domain.LeaveBalances;

public readonly record struct LeaveBalanceSnapshot(
    LeaveUnits Used,
    LeaveUnits Pending,
    long Version);

public sealed partial class LeaveBalance : AggregateRoot<LeaveBalanceId>, IAuditableEntity, ISoftDeletable
{
    private LeaveBalance() { }

    public LeaveBalanceRefId ReferenceId { get; private set; }
    public EmployeeRefId EmployeeRefId { get; private set; }
    public LeaveTypeId LeaveTypeId { get; private set; }
    public PolicyYear PolicyYear { get; private set; }
    public SignedLeaveUnits Entitled { get; private set; } = SignedLeaveUnits.Zero;
    public LeaveUnits CarriedOver { get; private set; } = LeaveUnits.Zero;
    public LeaveUnits Used { get; private set; } = LeaveUnits.Zero;
    public LeaveUnits Pending { get; private set; } = LeaveUnits.Zero;
    public LeaveUnits Expired { get; private set; } = LeaveUnits.Zero;
    public long Version { get; private set; }

    public decimal Available => Entitled.Value + CarriedOver.Value - Used.Value - Pending.Value - Expired.Value;

    public static LeaveBalance Create(
        EmployeeRefId employeeRefId,
        LeaveTypeId leaveTypeId,
        PolicyYear policyYear,
        SignedLeaveUnits? entitled = null,
        LeaveUnits? carriedOver = null)
    {
        return new LeaveBalance
        {
            Id = LeaveBalanceId.NewV7(),
            ReferenceId = LeaveBalanceRefId.Next(),
            EmployeeRefId = employeeRefId,
            LeaveTypeId = leaveTypeId,
            PolicyYear = policyYear,
            Entitled = entitled ?? SignedLeaveUnits.Zero,
            CarriedOver = carriedOver ?? LeaveUnits.Zero,
            Used = LeaveUnits.Zero,
            Pending = LeaveUnits.Zero,
            Expired = LeaveUnits.Zero,
            Version = 1
        };
    }

    public LeaveLedgerEntry Reserve(
        LeaveUnits units,
        bool allowNegative,
        LeaveRequestId requestId,
        LeaveRequestNo requestNo,
        string? actorId,
        DateTimeOffset occurredAt)
    {
        EnsurePositive(units, nameof(units));
        EnsureSufficientBalance(units.Value, allowNegative, "Insufficient leave balance.");

        Pending = Pending.Add(units);
        Version++;

        return LeaveLedgerEntry.Create(
            Id,
            LeaveLedgerTransactionType.Reserve,
            units.ToSigned(),
            referenceEntityId: requestId,
            remark: $"Reserved for leave request {requestNo.Value}.",
            createdBy: actorId,
            createdAt: occurredAt);
    }

    public LeaveLedgerEntry Commit(
        LeaveUnits units,
        LeaveRequestId requestId,
        LeaveRequestNo requestNo,
        string? remark,
        string? actorId,
        DateTimeOffset? occurredAt = null)
    {
        EnsurePositive(units, nameof(units));

        Pending = Pending.SubtractClamped(units);
        Used = Used.Add(units);
        Version++;

        return LeaveLedgerEntry.Create(
            Id,
            LeaveLedgerTransactionType.Commit,
            units.ToSigned(),
            referenceEntityId: requestId,
            remark: remark ?? $"Committed on approval of leave request {requestNo.Value}.",
            createdBy: actorId,
            createdAt: occurredAt);
    }

    public LeaveLedgerEntry Release(
        LeaveUnits units,
        LeaveRequestId requestId,
        string defaultRemark,
        string? remark,
        string? actorId,
        DateTimeOffset? occurredAt = null)
    {
        EnsurePositive(units, nameof(units));

        Pending = Pending.SubtractClamped(units);
        Version++;

        return LeaveLedgerEntry.Create(
            Id,
            LeaveLedgerTransactionType.Release,
            units.ToSigned(),
            referenceEntityId: requestId,
            remark: remark ?? defaultRemark,
            createdBy: actorId,
            createdAt: occurredAt);
    }

    public LeaveLedgerEntry RefundUsed(
        LeaveUnits units,
        LeaveRequestId requestId,
        LeaveRequestNo requestNo,
        string? remark,
        string? actorId,
        DateTimeOffset? occurredAt = null)
    {
        EnsurePositive(units, nameof(units));

        Used = Used.SubtractClamped(units);
        Version++;

        return LeaveLedgerEntry.Create(
            Id,
            LeaveLedgerTransactionType.Release,
            units.ToSigned(),
            referenceEntityId: requestId,
            remark: remark ?? $"Released on cancellation of leave request {requestNo.Value}.",
            createdBy: actorId,
            createdAt: occurredAt);
    }

    public LeaveLedgerEntry Accrue(LeaveUnits units, string? remark, string? actorId = null)
    {
        EnsurePositive(units, nameof(units));

        Entitled = Entitled.Add(units);
        Version++;

        return LeaveLedgerEntry.Create(
            Id,
            LeaveLedgerTransactionType.Accrual,
            units.ToSigned(),
            remark: remark,
            createdBy: actorId);
    }

    public LeaveLedgerEntry CarryOver(
        LeaveUnits units,
        DateOnly? expiresAt,
        string? remark,
        string? actorId = null)
    {
        EnsurePositive(units, nameof(units));

        CarriedOver = CarriedOver.Add(units);
        Version++;

        return LeaveLedgerEntry.Create(
            Id,
            LeaveLedgerTransactionType.CarryOver,
            units.ToSigned(),
            expiresAt: expiresAt,
            remark: remark,
            createdBy: actorId);
    }

    public LeaveLedgerEntry? Adjust(
        SignedLeaveUnits deltaUnits,
        bool allowNegative,
        string? remark,
        string? actorId = null)
    {
        if (deltaUnits.IsZero)
        {
            return null;
        }

        if (!allowNegative && Available + deltaUnits.Value < 0m)
        {
            throw new CustomException(
                $"Adjustment would result in a negative balance. Available: {Available:0.####}, delta: {deltaUnits.Value:0.####}.",
                [],
                HttpStatusCode.UnprocessableEntity);
        }

        Entitled = Entitled.Add(deltaUnits);
        Version++;

        return LeaveLedgerEntry.Create(
            Id,
            LeaveLedgerTransactionType.Adjust,
            deltaUnits,
            remark: remark,
            createdBy: actorId);
    }

    public LeaveLedgerEntry Expire(LeaveUnits units, string? remark = null)
    {
        EnsurePositive(units, nameof(units));

        Expired = Expired.Add(units);
        Version++;

        return LeaveLedgerEntry.Create(
            Id,
            LeaveLedgerTransactionType.Expire,
            units.ToSigned(),
            remark: remark);
    }

    public LeaveBalanceSnapshot CaptureSnapshot() => new(Used, Pending, Version);

    internal void RestoreSnapshot(LeaveBalanceSnapshot snapshot)
    {
        Used = snapshot.Used;
        Pending = snapshot.Pending;
        Version = snapshot.Version;
    }

    private void EnsureSufficientBalance(decimal requestedUnits, bool allowNegative, string prefix)
    {
        if (!allowNegative && Available < requestedUnits)
        {
            throw new CustomException(
                $"{prefix} Available: {Available:0.####}, requested: {requestedUnits:0.####}.",
                [],
                HttpStatusCode.UnprocessableEntity);
        }
    }

    private static void EnsurePositive(LeaveUnits units, string paramName)
    {
        if (!units.IsPositive)
        {
            throw new ArgumentOutOfRangeException(paramName, "Units must be greater than zero.");
        }
    }
}

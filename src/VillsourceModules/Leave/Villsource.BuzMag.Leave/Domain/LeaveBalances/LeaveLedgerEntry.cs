using FSH.Framework.Core.Domain;
using Villsource.BuzMag.Leave.Contracts.Constants;
using Villsource.BuzMag.Leave.Domain.Identifiers;
using Villsource.BuzMag.Leave.Domain.ValueObjects;

namespace Villsource.BuzMag.Leave.Domain.LeaveBalances;

public sealed class LeaveLedgerEntry : BaseEntity<LeaveLedgerEntryId>
{
    private LeaveLedgerEntry() { }

    public LeaveLedgerEntryRefId ReferenceId { get; private set; }
    public LeaveBalanceId LeaveBalanceId { get; private set; }
    public LeaveLedgerTransactionType TransactionType { get; private set; } = LeaveLedgerTransactionType.Accrual;
    public SignedLeaveUnits Amount { get; private set; } = SignedLeaveUnits.Zero;
    public LeaveRequestId? ReferenceEntityId { get; private set; }
    public DateOnly? ExpiresAt { get; private set; }
    public string? Remark { get; private set; }
    public DateTimeOffset CreatedAt { get; private set; }
    public string? CreatedBy { get; private set; }

    public static LeaveLedgerEntry Create(
        LeaveBalanceId leaveBalanceId,
        LeaveLedgerTransactionType transactionType,
        SignedLeaveUnits amount,
        LeaveRequestId? referenceEntityId = null,
        DateOnly? expiresAt = null,
        string? remark = null,
        string? createdBy = null,
        DateTimeOffset? createdAt = null)
    {
        ArgumentNullException.ThrowIfNull(transactionType);

        return new LeaveLedgerEntry
        {
            Id = LeaveLedgerEntryId.NewV7(),
            ReferenceId = LeaveLedgerEntryRefId.Next(),
            LeaveBalanceId = leaveBalanceId,
            TransactionType = transactionType,
            Amount = amount,
            ReferenceEntityId = referenceEntityId,
            ExpiresAt = expiresAt,
            Remark = DomainText.Optional(remark, LeaveRules.MaxRemarkLength),
            CreatedBy = DomainText.Optional(createdBy, LeaveRules.MaxActorIdLength),
            CreatedAt = createdAt ?? DateTimeOffset.UtcNow
        };
    }
}

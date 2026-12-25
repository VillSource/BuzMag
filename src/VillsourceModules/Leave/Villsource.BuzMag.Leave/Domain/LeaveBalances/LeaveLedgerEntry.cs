using FSH.Framework.Core.Domain;
using Villsource.BuzMag.Leave.Contracts.Constants;
using Villsource.Tool.UniqueKey;

namespace Villsource.BuzMag.Leave.Domain.LeaveBalances;

public sealed class LeaveLedgerEntry : BaseEntity<Guid>
{
    private LeaveLedgerEntry() { }

    public string ReferenceId { get; } = VillsourceId.Key;
    public Guid LeaveBalanceId { get; private set; }
    public LeaveLedgerTransactionType TransactionType { get; private set; } = LeaveLedgerTransactionType.Accrual;
    public decimal Amount { get; private set; }
    public Guid? ReferenceEntityId { get; private set; }
    public DateOnly? ExpiresAt { get; private set; }
    public string? Remark { get; private set; }
    public DateTimeOffset CreatedAt { get; private set; }
    public string? CreatedBy { get; private set; }

    public static LeaveLedgerEntry Create(
        Guid leaveBalanceId,
        LeaveLedgerTransactionType transactionType,
        decimal amount,
        Guid? referenceEntityId = null,
        DateOnly? expiresAt = null,
        string? remark = null,
        string? createdBy = null,
        DateTimeOffset? createdAt = null)
    {
        if (leaveBalanceId == Guid.Empty)
        {
            throw new ArgumentException("LeaveBalanceId is required.", nameof(leaveBalanceId));
        }

        ArgumentNullException.ThrowIfNull(transactionType);

        return new LeaveLedgerEntry
        {
            Id = Guid.CreateVersion7(),
            LeaveBalanceId = leaveBalanceId,
            TransactionType = transactionType,
            Amount = amount,
            ReferenceEntityId = referenceEntityId,
            ExpiresAt = expiresAt,
            Remark = LeaveRules.NormalizeOptionalText(remark, LeaveRules.MaxRemarkLength, nameof(remark)),
            CreatedBy = LeaveRules.NormalizeOptionalText(createdBy, LeaveRules.MaxActorIdLength, nameof(createdBy)),
            CreatedAt = createdAt ?? DateTimeOffset.UtcNow
        };
    }
}

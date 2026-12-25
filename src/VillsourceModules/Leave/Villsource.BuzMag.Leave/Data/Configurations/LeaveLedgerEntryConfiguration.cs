using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Villsource.BuzMag.Leave.Contracts.Constants;
using Villsource.BuzMag.Leave.Domain;
using Villsource.BuzMag.Leave.Domain.LeaveBalances;
using Villsource.Tool.UniqueKey;

namespace Villsource.BuzMag.Leave.Data.Configurations;

public sealed class LeaveLedgerEntryConfiguration : IEntityTypeConfiguration<LeaveLedgerEntry>
{
    public void Configure(EntityTypeBuilder<LeaveLedgerEntry> builder)
    {
        ArgumentNullException.ThrowIfNull(builder);

        builder.ToTable("LeaveLedgerEntries");
        builder.HasKey(x => x.Id);
        builder.Property(x => x.Id).ValueGeneratedNever();

        builder.HasIndex(x => x.ReferenceId).IsUnique();
        builder.HasIndex(x => new { x.LeaveBalanceId, x.CreatedAt });
        builder.HasIndex(x => x.ReferenceEntityId);

        builder.Property(x => x.ReferenceId).HasMaxLength(VillsourceId.KeySizes).IsRequired();
        builder.Property(x => x.TransactionType)
            .HasConversion(v => v.Key, v => LeaveLedgerTransactionType.FromKey(v))
            .HasMaxLength(LeaveRules.MaxEnumKeyLength)
            .IsRequired();
        builder.Property(x => x.Amount).HasPrecision(10, 4);
        builder.Property(x => x.Remark).HasMaxLength(LeaveRules.MaxRemarkLength);
        builder.Property(x => x.CreatedBy).HasMaxLength(LeaveRules.MaxActorIdLength);
    }
}

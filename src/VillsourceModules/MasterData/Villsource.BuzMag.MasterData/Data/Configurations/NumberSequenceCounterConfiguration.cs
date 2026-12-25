using Finbuckle.MultiTenant.EntityFrameworkCore.Extensions;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Villsource.BuzMag.MasterData.Domain.NumberSequences;
using Villsource.Tool.UniqueKey;

namespace Villsource.BuzMag.MasterData.Data.Configurations;

public sealed class NumberSequenceCounterConfiguration : IEntityTypeConfiguration<NumberSequenceCounter>
{
    public void Configure(EntityTypeBuilder<NumberSequenceCounter> builder)
    {
        ArgumentNullException.ThrowIfNull(builder);

        builder.ToTable("NumberSequenceCounters");
        builder.HasKey(x => x.Id);
        builder.Property(x => x.Id).ValueGeneratedNever();

        // Opt-in explicitly so ApplyTenantIsolationByDefault does not alter column order of the ON CONFLICT unique index.
        builder.IsMultiTenant();
        builder.Property<string>("TenantId").HasMaxLength(64).IsRequired();

        builder.HasIndex("TenantId", nameof(NumberSequenceCounter.ReferenceId)).IsUnique();
        builder.HasIndex(
                "TenantId",
                nameof(NumberSequenceCounter.RuleId),
                nameof(NumberSequenceCounter.ScopeBucketKey),
                nameof(NumberSequenceCounter.PeriodBucketKey))
            .IsUnique();

        builder.Property(x => x.ReferenceId).HasMaxLength(VillsourceId.KeySizes).IsRequired();
        builder.Property(x => x.ScopeBucketKey).HasMaxLength(150).IsRequired();
        builder.Property(x => x.PeriodBucketKey).HasMaxLength(50).IsRequired();
        builder.Property(x => x.LastFormattedNumber).HasMaxLength(200);

        builder.HasOne(x => x.Rule)
            .WithMany(r => r.Counters)
            .HasForeignKey(x => x.RuleId)
            .OnDelete(DeleteBehavior.Cascade);
    }
}

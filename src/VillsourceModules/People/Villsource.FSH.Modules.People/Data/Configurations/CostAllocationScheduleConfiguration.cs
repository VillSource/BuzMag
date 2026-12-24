using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Villsource.FSH.Modules.People.Domain.CostAllocations;
using Villsource.Tool.UniqueKey;

namespace Villsource.FSH.Modules.People.Data.Configurations;

public sealed class CostAllocationScheduleConfiguration : IEntityTypeConfiguration<CostAllocationSchedule>
{
    public void Configure(EntityTypeBuilder<CostAllocationSchedule> builder)
    {
        ArgumentNullException.ThrowIfNull(builder);

        builder.ToTable("CostAllocationSchedules");
        builder.HasKey(x => x.Id);
        builder.Property(x => x.Id).ValueGeneratedNever();

        builder.HasIndex(x => x.ReferenceId).IsUnique();
        builder.HasIndex(x => new { x.WorkRelationshipId, x.EffectiveFrom, x.EffectiveTo })
            .HasFilter("\"IsDeleted\" = FALSE");
        builder.HasIndex(x => x.SourceTransactionId)
            .HasFilter("\"SourceTransactionId\" IS NOT NULL AND \"IsDeleted\" = FALSE");

        builder.Property(x => x.ReferenceId).HasMaxLength(VillsourceId.KeySizes).IsRequired();
        builder.Property(x => x.Reason).HasMaxLength(CostAllocationRules.MaxReasonLength);

        builder.HasMany(x => x.Lines)
            .WithOne()
            .HasForeignKey(l => l.ScheduleId)
            .OnDelete(DeleteBehavior.Cascade);
        builder.Navigation(x => x.Lines).UsePropertyAccessMode(PropertyAccessMode.Field);
    }
}

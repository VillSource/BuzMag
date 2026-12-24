using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Villsource.FSH.Modules.People.Domain.CostAllocations;
using Villsource.Tool.UniqueKey;

namespace Villsource.FSH.Modules.People.Data.Configurations;

public sealed class CostAllocationLineConfiguration : IEntityTypeConfiguration<CostAllocationLine>
{
    public void Configure(EntityTypeBuilder<CostAllocationLine> builder)
    {
        ArgumentNullException.ThrowIfNull(builder);

        builder.ToTable("CostAllocationLines");
        builder.HasKey(x => x.Id);
        builder.Property(x => x.Id).ValueGeneratedNever();

        builder.HasIndex(x => new { x.ScheduleId, x.CostCenterRefId })
            .IsUnique()
            .HasFilter("\"IsDeleted\" = FALSE");

        builder.Property(x => x.CostCenterRefId).HasMaxLength(VillsourceId.KeySizes).IsRequired();
        builder.Property(x => x.CostCenterCode).HasMaxLength(CostAllocationRules.MaxCodeLength).IsRequired();
        builder.Property(x => x.Percentage).HasPrecision(6, 2);
    }
}

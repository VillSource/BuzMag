using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Villsource.BuzMag.MasterData.Domain.UnitsOfMeasure;
using Villsource.Tool.UniqueKey;

namespace Villsource.BuzMag.MasterData.Data.Configurations;

public sealed class UnitOfMeasureConversionConfiguration : IEntityTypeConfiguration<UnitOfMeasureConversion>
{
    public void Configure(EntityTypeBuilder<UnitOfMeasureConversion> builder)
    {
        ArgumentNullException.ThrowIfNull(builder);

        builder.ToTable("UomConversions");
        builder.HasKey(x => x.Id);
        builder.Property(x => x.Id).ValueGeneratedNever();

        builder.HasIndex(x => x.ReferenceId).IsUnique();
        builder.HasIndex(x => new { x.FromUomId, x.ToUomId }).IsUnique().HasFilter("\"IsDeleted\" = FALSE");

        builder.Property(x => x.ReferenceId).HasMaxLength(VillsourceId.KeySizes).IsRequired();
        builder.Property(x => x.Factor).HasPrecision(18, 8).IsRequired();
        builder.Property(x => x.Description).HasMaxLength(300);

        builder.HasOne(x => x.FromUom)
            .WithMany()
            .HasForeignKey(x => x.FromUomId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(x => x.ToUom)
            .WithMany()
            .HasForeignKey(x => x.ToUomId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}

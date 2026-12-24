using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Villsource.BuzMag.MasterData.Contracts.Constants;
using Villsource.BuzMag.MasterData.Domain.UnitsOfMeasure;
using Villsource.Tool.UniqueKey;

namespace Villsource.BuzMag.MasterData.Data.Configurations;

public sealed class UnitOfMeasureConfiguration : IEntityTypeConfiguration<UnitOfMeasure>
{
    public void Configure(EntityTypeBuilder<UnitOfMeasure> builder)
    {
        ArgumentNullException.ThrowIfNull(builder);

        builder.ToTable("UnitsOfMeasure");
        builder.HasKey(x => x.Id);
        builder.Property(x => x.Id).ValueGeneratedNever();

        builder.HasIndex(x => x.ReferenceId).IsUnique();
        builder.HasIndex(x => x.Code).IsUnique().HasFilter("\"IsDeleted\" = FALSE");
        builder.HasIndex(x => new { x.Dimension, x.IsBaseUnit, x.IsActive });

        builder.Property(x => x.ReferenceId).HasMaxLength(VillsourceId.KeySizes).IsRequired();
        builder.Property(x => x.Code).HasMaxLength(20).IsRequired();
        builder.Property(x => x.Name).HasMaxLength(150).IsRequired();
        builder.Property(x => x.InternationalName).HasMaxLength(150).IsRequired();
        builder.Property(x => x.Symbol).HasMaxLength(20).IsRequired();

        builder.Property(x => x.Dimension)
            .HasConversion(v => v.Key, v => UomDimension.Get(v))
            .HasMaxLength(30)
            .IsRequired();

        builder.Property(x => x.RoundingMode)
            .HasConversion(v => v.Key, v => RoundingMode.Get(v))
            .HasMaxLength(30)
            .IsRequired();
    }
}

using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Villsource.BuzMag.MasterData.Contracts.Constants;
using Villsource.BuzMag.MasterData.Domain.Geography;
using Villsource.Tool.UniqueKey;

namespace Villsource.BuzMag.MasterData.Data.Configurations;

public sealed class RegionConfiguration : IEntityTypeConfiguration<Region>
{
    public void Configure(EntityTypeBuilder<Region> builder)
    {
        ArgumentNullException.ThrowIfNull(builder);

        builder.ToTable("Regions");
        builder.HasKey(x => x.Id);
        builder.Property(x => x.Id).ValueGeneratedNever();

        builder.HasIndex(x => x.ReferenceId).IsUnique();
        builder.HasIndex(x => x.Code).IsUnique().HasFilter("\"IsDeleted\" = FALSE");
        builder.HasIndex(x => new { x.CountryId, x.RegionType, x.IsActive });

        builder.Property(x => x.ReferenceId).HasMaxLength(VillsourceId.KeySizes).IsRequired();
        builder.Property(x => x.Code).HasMaxLength(30).IsRequired();
        builder.Property(x => x.Name).HasMaxLength(200).IsRequired();
        builder.Property(x => x.InternationalName).HasMaxLength(200).IsRequired();
        builder.Property(x => x.PostalCodePrefix).HasMaxLength(20);

        builder.Property(x => x.RegionType)
            .HasConversion(v => v.Key, v => RegionType.Get(v))
            .HasMaxLength(30)
            .IsRequired();

        builder.HasOne(x => x.Country)
            .WithMany(c => c.Regions)
            .HasForeignKey(x => x.CountryId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(x => x.ParentRegion)
            .WithMany(r => r.Children)
            .HasForeignKey(x => x.ParentRegionId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.Navigation(x => x.Children).UsePropertyAccessMode(PropertyAccessMode.Field);
    }
}

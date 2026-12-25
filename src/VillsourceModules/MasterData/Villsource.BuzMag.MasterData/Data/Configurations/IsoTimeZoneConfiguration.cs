using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Villsource.BuzMag.MasterData.Domain.TimeZones;
using Villsource.Tool.UniqueKey;

namespace Villsource.BuzMag.MasterData.Data.Configurations;

public sealed class IsoTimeZoneConfiguration : IEntityTypeConfiguration<IsoTimeZone>
{
    public void Configure(EntityTypeBuilder<IsoTimeZone> builder)
    {
        ArgumentNullException.ThrowIfNull(builder);

        builder.ToTable("TimeZones");
        builder.HasKey(x => x.Id);
        builder.Property(x => x.Id).ValueGeneratedNever();

        builder.HasIndex(x => x.ReferenceId).IsUnique();
        builder.HasIndex(x => x.Code).IsUnique().HasFilter("\"IsDeleted\" = FALSE");
        builder.HasIndex(x => x.IsActive);
        builder.HasIndex(x => x.CountryCode);
        builder.HasIndex(x => x.BaseUtcOffsetMinutes);

        builder.Property(x => x.ReferenceId).HasMaxLength(VillsourceId.KeySizes).IsRequired();
        builder.Property(x => x.Code).HasMaxLength(64).IsRequired();
        builder.Property(x => x.WindowsId).HasMaxLength(64);
        builder.Property(x => x.CountryCode).HasMaxLength(2);
        builder.Property(x => x.Name).HasMaxLength(200).IsRequired();
        builder.Property(x => x.InternationalName).HasMaxLength(200).IsRequired();
        builder.Property(x => x.StandardAbbreviation).HasMaxLength(16);
        builder.Property(x => x.DaylightAbbreviation).HasMaxLength(16);
        builder.Property(x => x.UtcOffsetLabel).HasMaxLength(16).IsRequired();
    }
}

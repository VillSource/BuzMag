using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Villsource.BuzMag.MasterData.Domain.Geography;
using Villsource.Tool.UniqueKey;

namespace Villsource.BuzMag.MasterData.Data.Configurations;

public sealed class CountryConfiguration : IEntityTypeConfiguration<Country>
{
    public void Configure(EntityTypeBuilder<Country> builder)
    {
        ArgumentNullException.ThrowIfNull(builder);

        builder.ToTable("Countries");
        builder.HasKey(x => x.Id);
        builder.Property(x => x.Id).ValueGeneratedNever();

        builder.HasIndex(x => x.ReferenceId).IsUnique();
        builder.HasIndex(x => x.Alpha2Code).IsUnique().HasFilter("\"IsDeleted\" = FALSE");
        builder.HasIndex(x => x.Alpha3Code).IsUnique().HasFilter("\"IsDeleted\" = FALSE");

        builder.Property(x => x.ReferenceId).HasMaxLength(VillsourceId.KeySizes).IsRequired();
        builder.Property(x => x.Alpha2Code).HasMaxLength(2).IsRequired();
        builder.Property(x => x.Alpha3Code).HasMaxLength(3).IsRequired();
        builder.Property(x => x.NumericCode).HasMaxLength(10);
        builder.Property(x => x.Name).HasMaxLength(200).IsRequired();
        builder.Property(x => x.InternationalName).HasMaxLength(200).IsRequired();
        builder.Property(x => x.PhoneDialCode).HasMaxLength(20);
        builder.Property(x => x.DefaultCurrencyCode).HasMaxLength(10);
        builder.Property(x => x.PostalCodeRegex).HasMaxLength(150);
        builder.Property(x => x.AddressFormatTemplate).HasMaxLength(500);

        builder.Navigation(x => x.Regions).UsePropertyAccessMode(PropertyAccessMode.Field);
    }
}

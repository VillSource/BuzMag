using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Villsource.BuzMag.MasterData.Contracts.Constants;
using Villsource.BuzMag.MasterData.Domain.Currencies;
using Villsource.Tool.UniqueKey;

namespace Villsource.BuzMag.MasterData.Data.Configurations;

public sealed class CurrencyConfiguration : IEntityTypeConfiguration<Currency>
{
    public void Configure(EntityTypeBuilder<Currency> builder)
    {
        ArgumentNullException.ThrowIfNull(builder);

        builder.ToTable("Currencies");
        builder.HasKey(x => x.Id);
        builder.Property(x => x.Id).ValueGeneratedNever();

        builder.HasIndex(x => x.ReferenceId).IsUnique();
        builder.HasIndex(x => x.Code).IsUnique().HasFilter("\"IsDeleted\" = FALSE");
        builder.HasIndex(x => x.IsActive);

        builder.Property(x => x.ReferenceId).HasMaxLength(VillsourceId.KeySizes).IsRequired();
        builder.Property(x => x.Code).HasMaxLength(10).IsRequired();
        builder.Property(x => x.NumericCode).HasMaxLength(10);
        builder.Property(x => x.Name).HasMaxLength(150).IsRequired();
        builder.Property(x => x.InternationalName).HasMaxLength(150).IsRequired();
        builder.Property(x => x.Symbol).HasMaxLength(16).IsRequired();
        builder.Property(x => x.CashRoundingIncrement).HasPrecision(9, 4);

        builder.Property(x => x.RoundingMode)
            .HasConversion(v => v.Key, v => RoundingMode.Get(v))
            .HasMaxLength(30)
            .IsRequired();
    }
}

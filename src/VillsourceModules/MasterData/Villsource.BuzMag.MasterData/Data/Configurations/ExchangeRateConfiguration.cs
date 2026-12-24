using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Villsource.BuzMag.MasterData.Contracts.Constants;
using Villsource.BuzMag.MasterData.Domain.ExchangeRates;
using Villsource.Tool.UniqueKey;

namespace Villsource.BuzMag.MasterData.Data.Configurations;

public sealed class ExchangeRateConfiguration : IEntityTypeConfiguration<ExchangeRate>
{
    public void Configure(EntityTypeBuilder<ExchangeRate> builder)
    {
        ArgumentNullException.ThrowIfNull(builder);

        builder.ToTable("ExchangeRates");
        builder.HasKey(x => x.Id);
        builder.Property(x => x.Id).ValueGeneratedNever();

        builder.HasIndex(x => x.ReferenceId).IsUnique();
        builder.HasIndex(x => new { x.BaseCurrencyId, x.TargetCurrencyId, x.RateType, x.EffectiveDate })
            .IsUnique()
            .HasFilter("\"IsDeleted\" = FALSE");

        builder.Property(x => x.ReferenceId).HasMaxLength(VillsourceId.KeySizes).IsRequired();
        builder.Property(x => x.Rate).HasPrecision(18, 8).IsRequired();
        builder.Property(x => x.Source).HasMaxLength(100);

        builder.Property(x => x.RateType)
            .HasConversion(v => v.Key, v => ExchangeRateType.Get(v))
            .HasMaxLength(30)
            .IsRequired();

        builder.HasOne(x => x.BaseCurrency)
            .WithMany()
            .HasForeignKey(x => x.BaseCurrencyId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(x => x.TargetCurrency)
            .WithMany()
            .HasForeignKey(x => x.TargetCurrencyId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}

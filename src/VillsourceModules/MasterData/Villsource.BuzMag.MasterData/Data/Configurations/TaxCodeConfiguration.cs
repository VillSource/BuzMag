using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Villsource.BuzMag.MasterData.Contracts.Constants;
using Villsource.BuzMag.MasterData.Domain.TaxCodes;
using Villsource.Tool.UniqueKey;

namespace Villsource.BuzMag.MasterData.Data.Configurations;

public sealed class TaxCodeConfiguration : IEntityTypeConfiguration<TaxCode>
{
    public void Configure(EntityTypeBuilder<TaxCode> builder)
    {
        ArgumentNullException.ThrowIfNull(builder);

        builder.ToTable("TaxCodes");
        builder.HasKey(x => x.Id);
        builder.Property(x => x.Id).ValueGeneratedNever();

        builder.HasIndex(x => x.ReferenceId).IsUnique();
        builder.HasIndex(x => x.Code).IsUnique().HasFilter("\"IsDeleted\" = FALSE");
        builder.HasIndex(x => new { x.TaxType, x.IsActive, x.IsDefault });

        builder.Property(x => x.ReferenceId).HasMaxLength(VillsourceId.KeySizes).IsRequired();
        builder.Property(x => x.Code).HasMaxLength(30).IsRequired();
        builder.Property(x => x.Name).HasMaxLength(200).IsRequired();
        builder.Property(x => x.InternationalName).HasMaxLength(200).IsRequired();
        builder.Property(x => x.Rate).HasPrecision(9, 4).IsRequired();
        builder.Property(x => x.SalesGlAccountCode).HasMaxLength(50);
        builder.Property(x => x.PurchaseGlAccountCode).HasMaxLength(50);

        builder.Property(x => x.TaxType)
            .HasConversion(v => v.Key, v => TaxType.Get(v))
            .HasMaxLength(40)
            .IsRequired();

        builder.Property(x => x.RoundingMode)
            .HasConversion(v => v.Key, v => RoundingMode.Get(v))
            .HasMaxLength(30)
            .IsRequired();
    }
}

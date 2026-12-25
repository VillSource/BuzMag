using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Villsource.BuzMag.MasterData.Contracts.Constants;
using Villsource.BuzMag.MasterData.Domain.NumberSequences;
using Villsource.Tool.UniqueKey;

namespace Villsource.BuzMag.MasterData.Data.Configurations;

public sealed class NumberSequenceRuleConfiguration : IEntityTypeConfiguration<NumberSequenceRule>
{
    public void Configure(EntityTypeBuilder<NumberSequenceRule> builder)
    {
        ArgumentNullException.ThrowIfNull(builder);

        builder.ToTable("NumberSequenceRules");
        builder.HasKey(x => x.Id);
        builder.Property(x => x.Id).ValueGeneratedNever();

        builder.HasIndex(x => x.ReferenceId).IsUnique();
        builder.HasIndex(x => x.Code).IsUnique().HasFilter("\"IsDeleted\" = FALSE");
        builder.HasIndex(x => new { x.DocumentTypeCode, x.LegalEntityRefId, x.ScopeCode, x.IsActive });

        builder.Property(x => x.ReferenceId).HasMaxLength(VillsourceId.KeySizes).IsRequired();
        builder.Property(x => x.Code).HasMaxLength(60).IsRequired();
        builder.Property(x => x.Name).HasMaxLength(200).IsRequired();
        builder.Property(x => x.InternationalName).HasMaxLength(200).IsRequired();
        builder.Property(x => x.DocumentTypeCode).HasMaxLength(30).IsRequired();
        builder.Property(x => x.LegalEntityRefId).HasMaxLength(VillsourceId.KeySizes);
        builder.Property(x => x.LegalEntityCode).HasMaxLength(50);
        builder.Property(x => x.ScopeCode).HasMaxLength(50);
        builder.Property(x => x.Prefix).HasMaxLength(40);
        builder.Property(x => x.Suffix).HasMaxLength(40);
        builder.Property(x => x.FormatTemplate).HasMaxLength(200).IsRequired();
        builder.Property(x => x.TimeZoneId).HasMaxLength(100).IsRequired();
        builder.Property(x => x.PaddingChar).HasMaxLength(1).IsRequired();

        builder.Property(x => x.ResetPolicy)
            .HasConversion(v => v.Key, v => SequenceResetPolicy.Get(v))
            .HasMaxLength(30)
            .IsRequired();

        builder.Property(x => x.OverflowPolicy)
            .HasConversion(v => v.Key, v => SequenceOverflowPolicy.Get(v))
            .HasMaxLength(20)
            .IsRequired();

        builder.Navigation(x => x.Counters).UsePropertyAccessMode(PropertyAccessMode.Field);
    }
}

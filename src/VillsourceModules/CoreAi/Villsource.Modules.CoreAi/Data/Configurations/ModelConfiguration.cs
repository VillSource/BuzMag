using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Villsource.Modules.CoreAi.Contracts.Constaints;
using Villsource.Modules.CoreAi.Domain.ModelConfigs;
using Villsource.Tool.UniqueKey;

namespace Villsource.Modules.CoreAi.Data.Configurations;

public sealed class ModelConfiguration : IEntityTypeConfiguration<Model>
{
    public void Configure(EntityTypeBuilder<Model> builder)
    {
        ArgumentNullException.ThrowIfNull(builder);

        builder.ToTable("Models");
        builder.HasKey(e => e.Id);
        builder.Property(e => e.Id).ValueGeneratedNever();

        builder.HasIndex(e => e.ReferenceId).IsUnique();
        builder.HasIndex(e => new { e.ProviderId, e.Name }).IsUnique().HasFilter("\"IsDeleted\" = FALSE");

        builder.Property(e => e.ReferenceId).HasMaxLength(VillsourceId.KeySizes).IsRequired();
        builder.Property(e => e.Name).HasMaxLength(150).IsRequired();
        builder.Property(e => e.Level)
            .HasConversion(v => v.Key, v => IntelligentLevel.Get(v))
            .HasMaxLength(32)
            .IsRequired();
    }
}
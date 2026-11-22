using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Villsource.Modules.CoreAi.Domain.ModelConfigs;
using Villsource.Tool.UniqueKey;

namespace Villsource.Modules.CoreAi.Data.Configurations;

public sealed class ProviderConfiguration : IEntityTypeConfiguration<Provider>
{
    public void Configure(EntityTypeBuilder<Provider> builder)
    {
        ArgumentNullException.ThrowIfNull(builder);

        builder.ToTable("Providers");
        builder.HasKey(e => e.Id);
        builder.Property(e => e.Id).ValueGeneratedNever();

        builder.HasIndex(e => e.ReferenceId).IsUnique();
        builder.HasIndex(e => e.Name).IsUnique().HasFilter("\"IsDeleted\" = FALSE");

        builder.Property(e => e.ReferenceId).HasMaxLength(VillsourceId.KeySizes).IsRequired();
        builder.Property(e => e.Name).HasMaxLength(150).IsRequired();
        builder.Property(e => e.BaseUrl).HasMaxLength(500);
        builder.Property(e => e.KeyHint).HasMaxLength(32).IsRequired();
        builder.Property(e => e.KeyEncrypted).HasMaxLength(2048).IsRequired();

        builder.HasMany(e => e.Models)
            .WithOne(m => m.Provider)
            .HasForeignKey(m => m.ProviderId)
            .OnDelete(DeleteBehavior.NoAction);

        builder.Navigation(e => e.Models)
            .UsePropertyAccessMode(PropertyAccessMode.Field);
    }
}
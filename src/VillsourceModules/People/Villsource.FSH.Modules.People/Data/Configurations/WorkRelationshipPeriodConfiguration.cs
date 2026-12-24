using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Villsource.FSH.Modules.People.Domain.WorkRelationships;
using Villsource.Tool.UniqueKey;

namespace Villsource.FSH.Modules.People.Data.Configurations;

public sealed class WorkRelationshipPeriodConfiguration : IEntityTypeConfiguration<WorkRelationshipPeriod>
{
    public void Configure(EntityTypeBuilder<WorkRelationshipPeriod> builder)
    {
        ArgumentNullException.ThrowIfNull(builder);

        builder.ToTable("WorkRelationshipPeriods");
        builder.HasKey(x => x.Id);
        builder.Property(x => x.Id).ValueGeneratedNever();

        builder.HasIndex(x => x.ReferenceId).IsUnique();
        builder.HasIndex(x => new { x.WorkRelationshipId, x.EffectiveFrom, x.EffectiveTo })
            .HasFilter("\"IsDeleted\" = FALSE");
        builder.HasIndex(x => x.SourceTransactionId)
            .HasFilter("\"SourceTransactionId\" IS NOT NULL AND \"IsDeleted\" = FALSE");

        builder.Property(x => x.ReferenceId).HasMaxLength(VillsourceId.KeySizes).IsRequired();
        builder.Property(x => x.Status).HasMaxLength(40).IsRequired();
        builder.Property(x => x.EngagementCategory).HasMaxLength(40).IsRequired();
        builder.Property(x => x.ReasonCode).HasMaxLength(WorkRelationshipRules.MaxReasonLength);
    }
}

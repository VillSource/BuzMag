using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Villsource.FSH.Modules.People.Domain.PositionAssignments;
using Villsource.Tool.UniqueKey;

namespace Villsource.FSH.Modules.People.Data.Configurations;

public sealed class PositionAssignmentConfiguration : IEntityTypeConfiguration<PositionAssignment>
{
    public void Configure(EntityTypeBuilder<PositionAssignment> builder)
    {
        ArgumentNullException.ThrowIfNull(builder);

        builder.ToTable("PositionAssignments");
        builder.HasKey(x => x.Id);
        builder.Property(x => x.Id).ValueGeneratedNever();

        builder.HasIndex(x => x.ReferenceId).IsUnique();
        builder.HasIndex(x => new { x.PositionRefId, x.ConsumesHeadcount, x.EffectiveFrom, x.EffectiveTo })
            .HasFilter("\"IsDeleted\" = FALSE");
        builder.HasIndex(x => new { x.WorkRelationshipId, x.IsPrimary, x.EffectiveFrom, x.EffectiveTo })
            .HasFilter("\"IsDeleted\" = FALSE");
        builder.HasIndex(x => new { x.PersonId, x.EffectiveFrom, x.EffectiveTo })
            .HasFilter("\"IsDeleted\" = FALSE");
        builder.HasIndex(x => x.SourceTransactionId)
            .HasFilter("\"SourceTransactionId\" IS NOT NULL AND \"IsDeleted\" = FALSE");

        builder.Property(x => x.ReferenceId).HasMaxLength(VillsourceId.KeySizes).IsRequired();
        builder.Property(x => x.LegalEntityRefId).HasMaxLength(VillsourceId.KeySizes).IsRequired();
        builder.Property(x => x.OrgUnitRefId).HasMaxLength(VillsourceId.KeySizes).IsRequired();
        builder.Property(x => x.PositionRefId).HasMaxLength(VillsourceId.KeySizes).IsRequired();
        builder.Property(x => x.PositionCode).HasMaxLength(PositionAssignmentRules.MaxCodeLength).IsRequired();
        builder.Property(x => x.PositionTitle).HasMaxLength(PositionAssignmentRules.MaxTitleLength).IsRequired();
        builder.Property(x => x.DefaultCostCenterRefId).HasMaxLength(VillsourceId.KeySizes);
        builder.Property(x => x.WorkLocationTaxBranchRefId).HasMaxLength(VillsourceId.KeySizes);
        builder.Property(x => x.AssignmentType).HasMaxLength(40).IsRequired();
        builder.Property(x => x.FtePercentage).HasPrecision(6, 2);
        builder.Property(x => x.Reason).HasMaxLength(PositionAssignmentRules.MaxReasonLength);
    }
}

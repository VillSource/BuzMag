using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Villsource.FSH.Modules.People.Domain.WorkRelationships;
using Villsource.Tool.UniqueKey;

namespace Villsource.FSH.Modules.People.Data.Configurations;

public sealed class WorkRelationshipConfiguration : IEntityTypeConfiguration<WorkRelationship>
{
    public void Configure(EntityTypeBuilder<WorkRelationship> builder)
    {
        ArgumentNullException.ThrowIfNull(builder);

        builder.ToTable("WorkRelationships");
        builder.HasKey(x => x.Id);
        builder.Property(x => x.Id).ValueGeneratedNever();

        builder.HasIndex(x => x.ReferenceId).IsUnique();
        builder.HasIndex(x => new { x.LegalEntityRefId, x.WorkerCode })
            .IsUnique()
            .HasFilter("\"IsDeleted\" = FALSE");
        builder.HasIndex(x => new { x.PersonId, x.IsActive })
            .HasFilter("\"IsDeleted\" = FALSE");
        builder.HasIndex(x => new { x.LegalEntityRefId, x.CurrentStatus, x.WorkerType })
            .HasFilter("\"IsDeleted\" = FALSE");

        builder.Property(x => x.ReferenceId).HasMaxLength(VillsourceId.KeySizes).IsRequired();
        builder.Property(x => x.LegalEntityRefId).HasMaxLength(VillsourceId.KeySizes).IsRequired();
        builder.Property(x => x.WorkerCode).HasMaxLength(WorkRelationshipRules.MaxWorkerCodeLength).IsRequired();
        builder.Property(x => x.WorkerType).HasMaxLength(40).IsRequired();
        builder.Property(x => x.EngagementCategory).HasMaxLength(40).IsRequired();
        builder.Property(x => x.AgencyVendorRefId).HasMaxLength(VillsourceId.KeySizes);
        builder.Property(x => x.CurrentStatus).HasMaxLength(40).IsRequired();
        builder.Property(x => x.TerminationCategory).HasMaxLength(50);
        builder.Property(x => x.TerminationReason).HasMaxLength(WorkRelationshipRules.MaxReasonLength);

        builder.HasOne(x => x.Person)
            .WithMany()
            .HasForeignKey(x => x.PersonId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasMany(x => x.Periods)
            .WithOne()
            .HasForeignKey(p => p.WorkRelationshipId)
            .OnDelete(DeleteBehavior.Cascade);
        builder.Navigation(x => x.Periods).UsePropertyAccessMode(PropertyAccessMode.Field);

        builder.HasMany(x => x.PositionAssignments)
            .WithOne()
            .HasForeignKey(a => a.WorkRelationshipId)
            .OnDelete(DeleteBehavior.Cascade);
        builder.Navigation(x => x.PositionAssignments).UsePropertyAccessMode(PropertyAccessMode.Field);

        builder.HasMany(x => x.CostAllocationSchedules)
            .WithOne()
            .HasForeignKey(s => s.WorkRelationshipId)
            .OnDelete(DeleteBehavior.Cascade);
        builder.Navigation(x => x.CostAllocationSchedules).UsePropertyAccessMode(PropertyAccessMode.Field);
    }
}

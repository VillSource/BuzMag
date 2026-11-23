using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Villsource.FSH.Modules.Employees.Domain.Employments;
using Villsource.Tool.UniqueKey;

namespace Villsource.FSH.Modules.Employees.Data.Configurations;

public sealed class EmploymentConfiguration : IEntityTypeConfiguration<Employment>
{
    public void Configure(EntityTypeBuilder<Employment> builder)
    {
        ArgumentNullException.ThrowIfNull(builder);

        builder.ToTable("Employments");
        builder.HasKey(a => a.Id);
        builder.Property(a => a.Id).ValueGeneratedNever();

        builder.HasIndex(a => a.ReferenceId).IsUnique();
        builder.HasIndex(a => new { a.EmployeeId, a.IsActive, a.IsPrimary })
            .HasFilter("\"IsDeleted\" = FALSE");
        builder.HasIndex(a => new { a.PositionRefId, a.IsActive })
            .HasFilter("\"IsDeleted\" = FALSE");
        builder.HasIndex(a => new { a.LegalEntityRefId, a.OrgUnitRefId })
            .HasFilter("\"IsDeleted\" = FALSE");

        builder.Property(a => a.ReferenceId).HasMaxLength(VillsourceId.KeySizes).IsRequired();
        builder.Property(a => a.PositionRefId).HasMaxLength(VillsourceId.KeySizes).IsRequired();
        builder.Property(a => a.PositionCode).HasMaxLength(EmploymentRules.MaxPositionCodeLength).IsRequired();
        builder.Property(a => a.PositionTitle).HasMaxLength(EmploymentRules.MaxPositionTitleLength).IsRequired();
        builder.Property(a => a.LegalEntityRefId).HasMaxLength(VillsourceId.KeySizes).IsRequired();
        builder.Property(a => a.OrgUnitRefId).HasMaxLength(VillsourceId.KeySizes).IsRequired();

        builder.Property(a => a.AssignmentType).HasMaxLength(EmploymentRules.MaxAssignmentTypeLength).IsRequired();
        builder.Property(a => a.FtePercentage).HasPrecision(5, 2).IsRequired();
        builder.Property(a => a.Reason).HasMaxLength(EmploymentRules.MaxReasonLength);

        builder.HasMany(a => a.Contracts)
            .WithOne(c => c.Employment)
            .HasForeignKey(c => c.EmploymentId)
            .OnDelete(DeleteBehavior.SetNull);

        builder.Navigation(a => a.Contracts)
            .UsePropertyAccessMode(PropertyAccessMode.Field);
    }
}

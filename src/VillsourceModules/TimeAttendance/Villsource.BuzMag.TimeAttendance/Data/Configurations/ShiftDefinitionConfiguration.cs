using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Villsource.BuzMag.TimeAttendance.Domain;
using Villsource.BuzMag.TimeAttendance.Domain.Shifts;
using Villsource.Tool.UniqueKey;

namespace Villsource.BuzMag.TimeAttendance.Data.Configurations;

public sealed class ShiftDefinitionConfiguration : IEntityTypeConfiguration<ShiftDefinition>
{
    public void Configure(EntityTypeBuilder<ShiftDefinition> builder)
    {
        ArgumentNullException.ThrowIfNull(builder);

        builder.ToTable("ShiftDefinitions");
        builder.HasKey(x => x.Id);
        builder.Property(x => x.Id).ValueGeneratedNever();

        builder.HasIndex(x => x.ReferenceId).IsUnique();
        builder.HasIndex(x => x.Code)
            .IsUnique()
            .HasFilter("\"IsDeleted\" = FALSE");

        builder.Property(x => x.ReferenceId).HasMaxLength(VillsourceId.KeySizes).IsRequired();
        builder.Property(x => x.Code).HasMaxLength(TimeAttendanceRules.MaxCodeLength).IsRequired();
        builder.Property(x => x.Name).HasMaxLength(TimeAttendanceRules.MaxNameLength).IsRequired();
        builder.Property(x => x.ColorHex).HasMaxLength(TimeAttendanceRules.MaxColorHexLength);
    }
}

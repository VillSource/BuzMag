using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Villsource.BuzMag.TimeAttendance.Domain.Assignments;
using Villsource.Tool.UniqueKey;

namespace Villsource.BuzMag.TimeAttendance.Data.Configurations;

public sealed class EmployeeScheduleAssignmentConfiguration : IEntityTypeConfiguration<EmployeeScheduleAssignment>
{
    public void Configure(EntityTypeBuilder<EmployeeScheduleAssignment> builder)
    {
        ArgumentNullException.ThrowIfNull(builder);

        builder.ToTable("EmployeeScheduleAssignments");
        builder.HasKey(x => x.Id);
        builder.Property(x => x.Id).ValueGeneratedNever();

        builder.HasIndex(x => x.ReferenceId).IsUnique();
        builder.HasIndex(x => new { x.EmployeeRefId, x.EffectiveFrom, x.EffectiveTo });

        builder.Property(x => x.ReferenceId).HasMaxLength(VillsourceId.KeySizes).IsRequired();
        builder.Property(x => x.EmployeeRefId).HasMaxLength(Domain.TimeAttendanceRules.MaxRefIdLength).IsRequired();
        builder.Property(x => x.HolidayCalendarOverrideRefId).HasMaxLength(Domain.TimeAttendanceRules.MaxRefIdLength);
    }
}

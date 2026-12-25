using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Villsource.BuzMag.TimeAttendance.Domain.Schedules;
using Villsource.Tool.UniqueKey;

namespace Villsource.BuzMag.TimeAttendance.Data.Configurations;

public sealed class WorkSchedulePatternDayConfiguration : IEntityTypeConfiguration<WorkSchedulePatternDay>
{
    public void Configure(EntityTypeBuilder<WorkSchedulePatternDay> builder)
    {
        ArgumentNullException.ThrowIfNull(builder);

        builder.ToTable("WorkSchedulePatternDays");
        builder.HasKey(x => x.Id);
        builder.Property(x => x.Id).ValueGeneratedNever();

        builder.HasIndex(x => x.ReferenceId).IsUnique();
        builder.HasIndex(x => new { x.WorkScheduleTemplateId, x.DayIndex })
            .IsUnique()
            .HasFilter("\"IsDeleted\" = FALSE");

        builder.Property(x => x.ReferenceId).HasMaxLength(VillsourceId.KeySizes).IsRequired();
    }
}

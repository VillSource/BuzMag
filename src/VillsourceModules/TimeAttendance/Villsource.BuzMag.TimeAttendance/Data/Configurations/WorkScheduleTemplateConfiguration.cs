using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Villsource.BuzMag.TimeAttendance.Contracts.Constants;
using Villsource.BuzMag.TimeAttendance.Domain;
using Villsource.BuzMag.TimeAttendance.Domain.Schedules;
using Villsource.Tool.UniqueKey;

namespace Villsource.BuzMag.TimeAttendance.Data.Configurations;

public sealed class WorkScheduleTemplateConfiguration : IEntityTypeConfiguration<WorkScheduleTemplate>
{
    public void Configure(EntityTypeBuilder<WorkScheduleTemplate> builder)
    {
        ArgumentNullException.ThrowIfNull(builder);

        builder.ToTable("WorkScheduleTemplates");
        builder.HasKey(x => x.Id);
        builder.Property(x => x.Id).ValueGeneratedNever();

        builder.HasIndex(x => x.ReferenceId).IsUnique();
        builder.HasIndex(x => x.Code)
            .IsUnique()
            .HasFilter("\"IsDeleted\" = FALSE");

        builder.Property(x => x.ReferenceId).HasMaxLength(VillsourceId.KeySizes).IsRequired();
        builder.Property(x => x.Code).HasMaxLength(TimeAttendanceRules.MaxCodeLength).IsRequired();
        builder.Property(x => x.Name).HasMaxLength(TimeAttendanceRules.MaxNameLength).IsRequired();

        builder.Property(x => x.ScheduleMode)
            .HasConversion(v => v.Key, v => ScheduleMode.FromKey(v))
            .HasMaxLength(TimeAttendanceRules.MaxSmartEnumKeyLength)
            .IsRequired();

        builder.Property(x => x.HolidayBehavior)
            .HasConversion(v => v.Key, v => HolidayBehavior.FromKey(v))
            .HasMaxLength(TimeAttendanceRules.MaxSmartEnumKeyLength)
            .IsRequired();

        builder.HasMany(x => x.PatternDays)
            .WithOne()
            .HasForeignKey(x => x.WorkScheduleTemplateId)
            .OnDelete(DeleteBehavior.NoAction);

        builder.Navigation(x => x.PatternDays)
            .UsePropertyAccessMode(PropertyAccessMode.Field);
    }
}

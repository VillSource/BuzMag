using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Villsource.BuzMag.TimeAttendance.Contracts.Constants;
using Villsource.BuzMag.TimeAttendance.Domain;
using Villsource.BuzMag.TimeAttendance.Domain.Roster;
using Villsource.Tool.UniqueKey;

namespace Villsource.BuzMag.TimeAttendance.Data.Configurations;

public sealed class ShiftRosterEntryConfiguration : IEntityTypeConfiguration<ShiftRosterEntry>
{
    public void Configure(EntityTypeBuilder<ShiftRosterEntry> builder)
    {
        ArgumentNullException.ThrowIfNull(builder);

        builder.ToTable("ShiftRosterEntries");
        builder.HasKey(x => x.Id);
        builder.Property(x => x.Id).ValueGeneratedNever();

        builder.HasIndex(x => x.ReferenceId).IsUnique();
        builder.HasIndex(x => new { x.EmployeeRefId, x.WorkDate })
            .IsUnique()
            .HasFilter("\"IsDeleted\" = FALSE");

        builder.Property(x => x.ReferenceId).HasMaxLength(VillsourceId.KeySizes).IsRequired();
        builder.Property(x => x.EmployeeRefId).HasMaxLength(TimeAttendanceRules.MaxRefIdLength).IsRequired();

        builder.Property(x => x.EntryType)
            .HasConversion(v => v.Key, v => RosterEntryType.FromKey(v))
            .HasMaxLength(TimeAttendanceRules.MaxSmartEnumKeyLength)
            .IsRequired();

        builder.Property(x => x.Status)
            .HasConversion(v => v.Key, v => RosterStatus.FromKey(v))
            .HasMaxLength(TimeAttendanceRules.MaxSmartEnumKeyLength)
            .IsRequired();

        builder.Property(x => x.Note).HasMaxLength(TimeAttendanceRules.MaxNoteLength);
    }
}

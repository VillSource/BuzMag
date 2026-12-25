using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Villsource.BuzMag.Leave.Contracts.Constants;
using Villsource.BuzMag.Leave.Domain;
using Villsource.BuzMag.Leave.Domain.Requests;

namespace Villsource.BuzMag.Leave.Data.Configurations;

public sealed class LeaveRequestDayConfiguration : IEntityTypeConfiguration<LeaveRequestDay>
{
    public void Configure(EntityTypeBuilder<LeaveRequestDay> builder)
    {
        ArgumentNullException.ThrowIfNull(builder);

        builder.ToTable("LeaveRequestDays");
        builder.HasKey(x => x.Id);
        builder.Property(x => x.Id).ValueGeneratedNever();

        builder.HasIndex(x => new { x.LeaveRequestId, x.LeaveDate }).IsUnique();

        builder.Property(x => x.Portion)
            .HasConversion(v => v.Key, v => LeaveDayPortion.FromKey(v))
            .HasMaxLength(LeaveRules.MaxEnumKeyLength)
            .IsRequired();
        builder.Property(x => x.DeductedUnits).HasPrecision(10, 4);
        builder.Property(x => x.ResolvedDayType).HasMaxLength(LeaveRules.MaxResolvedDayTypeLength).IsRequired();
        builder.Property(x => x.ShiftDefinitionRefId).HasMaxLength(LeaveRules.MaxRefIdLength);
    }
}

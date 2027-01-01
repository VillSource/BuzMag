using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Villsource.BuzMag.Leave.Domain;
using Villsource.BuzMag.Leave.Domain.LeaveTypes;

namespace Villsource.BuzMag.Leave.Data.Configurations;

public sealed class LeaveTypeConfiguration : IEntityTypeConfiguration<LeaveType>
{
    public void Configure(EntityTypeBuilder<LeaveType> builder)
    {
        ArgumentNullException.ThrowIfNull(builder);

        builder.ToTable("LeaveTypes");
        builder.HasKey(x => x.Id);
        builder.Property(x => x.Id).ValueGeneratedNever();

        builder.HasIndex(x => x.ReferenceId).IsUnique();
        builder.HasIndex(x => x.Code)
            .IsUnique()
            .HasFilter("\"IsDeleted\" = FALSE");

        builder.Property(x => x.ReferenceId).IsRequired();
        builder.Property(x => x.Code).IsRequired();
        builder.Property(x => x.Name).HasMaxLength(LeaveRules.MaxNameLength).IsRequired();
        builder.Property(x => x.InternationalName).HasMaxLength(LeaveRules.MaxNameLength);
        builder.Ignore(x => x.Capabilities);
    }
}

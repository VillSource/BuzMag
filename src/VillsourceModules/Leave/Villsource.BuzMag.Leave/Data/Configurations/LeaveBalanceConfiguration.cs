using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Villsource.BuzMag.Leave.Domain.LeaveBalances;
using Villsource.Tool.UniqueKey;

namespace Villsource.BuzMag.Leave.Data.Configurations;

public sealed class LeaveBalanceConfiguration : IEntityTypeConfiguration<LeaveBalance>
{
    public void Configure(EntityTypeBuilder<LeaveBalance> builder)
    {
        ArgumentNullException.ThrowIfNull(builder);

        builder.ToTable("LeaveBalances");
        builder.HasKey(x => x.Id);
        builder.Property(x => x.Id).ValueGeneratedNever();

        builder.HasIndex(x => x.ReferenceId).IsUnique();
        builder.HasIndex(x => new { x.EmployeeRefId, x.LeaveTypeId, x.PolicyYear })
            .IsUnique()
            .HasFilter("\"IsDeleted\" = FALSE");

        builder.Property(x => x.ReferenceId).HasMaxLength(VillsourceId.KeySizes).IsRequired();
        builder.Property(x => x.EmployeeRefId).HasMaxLength(Domain.LeaveRules.MaxRefIdLength).IsRequired();
        builder.Property(x => x.Entitled).HasPrecision(10, 4);
        builder.Property(x => x.CarriedOver).HasPrecision(10, 4);
        builder.Property(x => x.Used).HasPrecision(10, 4);
        builder.Property(x => x.Pending).HasPrecision(10, 4);
        builder.Property(x => x.Expired).HasPrecision(10, 4);
        builder.Property(x => x.Version).IsConcurrencyToken();
        builder.Ignore(x => x.Available);
    }
}

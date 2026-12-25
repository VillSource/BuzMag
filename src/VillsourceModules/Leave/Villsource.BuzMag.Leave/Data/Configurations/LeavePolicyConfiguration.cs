using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Villsource.BuzMag.Leave.Contracts.Constants;
using Villsource.BuzMag.Leave.Domain;
using Villsource.BuzMag.Leave.Domain.LeavePolicies;
using Villsource.Tool.UniqueKey;

namespace Villsource.BuzMag.Leave.Data.Configurations;

public sealed class LeavePolicyConfiguration : IEntityTypeConfiguration<LeavePolicy>
{
    public void Configure(EntityTypeBuilder<LeavePolicy> builder)
    {
        ArgumentNullException.ThrowIfNull(builder);

        builder.ToTable("LeavePolicies");
        builder.HasKey(x => x.Id);
        builder.Property(x => x.Id).ValueGeneratedNever();

        builder.HasIndex(x => x.ReferenceId).IsUnique();
        builder.HasIndex(x => x.Code)
            .IsUnique()
            .HasFilter("\"IsDeleted\" = FALSE");

        builder.Property(x => x.ReferenceId).HasMaxLength(VillsourceId.KeySizes).IsRequired();
        builder.Property(x => x.Code).HasMaxLength(LeaveRules.MaxCodeLength).IsRequired();
        builder.Property(x => x.Name).HasMaxLength(LeaveRules.MaxNameLength).IsRequired();
        builder.Property(x => x.AccrualType)
            .HasConversion(v => v.Key, v => AccrualType.FromKey(v))
            .HasMaxLength(LeaveRules.MaxEnumKeyLength)
            .IsRequired();
        builder.Property(x => x.MaxCarryOverDays).HasPrecision(10, 4);

        builder.HasMany(x => x.EntitlementRules)
            .WithOne()
            .HasForeignKey(x => x.LeavePolicyId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.Navigation(x => x.EntitlementRules).UsePropertyAccessMode(PropertyAccessMode.Field);
    }
}

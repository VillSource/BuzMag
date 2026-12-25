using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Villsource.BuzMag.Leave.Domain.LeavePolicies;

namespace Villsource.BuzMag.Leave.Data.Configurations;

public sealed class LeaveEntitlementRuleConfiguration : IEntityTypeConfiguration<LeaveEntitlementRule>
{
    public void Configure(EntityTypeBuilder<LeaveEntitlementRule> builder)
    {
        ArgumentNullException.ThrowIfNull(builder);

        builder.ToTable("LeaveEntitlementRules");
        builder.HasKey(x => x.Id);
        builder.Property(x => x.Id).ValueGeneratedNever();

        builder.HasIndex(x => new { x.LeavePolicyId, x.MinTenureMonths });
        builder.Property(x => x.EntitlementUnits).HasPrecision(10, 4);
    }
}

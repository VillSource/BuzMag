using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Villsource.BuzMag.Workflows.Domain.Tasks;

namespace Villsource.BuzMag.Workflows.Data.Configurations;

public sealed class StatusDeliveryConfiguration : IEntityTypeConfiguration<StatusDelivery>
{
    public void Configure(EntityTypeBuilder<StatusDelivery> builder)
    {
        ArgumentNullException.ThrowIfNull(builder);
        builder.ToTable("StatusDeliveries");
        builder.Property<string>("TenantId").HasMaxLength(64);
        builder.HasIndex("TenantId", "EventId", "Consumer").IsUnique();
        builder.HasIndex("TenantId", "InstanceId", "Consumer", "Revision");
    }
}

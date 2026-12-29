using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Villsource.BuzMag.Workflows.Domain.Tasks;

namespace Villsource.BuzMag.Workflows.Data.Configurations;

internal sealed class AssignmentEmailDeliveryConfiguration : IEntityTypeConfiguration<AssignmentEmailDelivery>
{
    public void Configure(EntityTypeBuilder<AssignmentEmailDelivery> builder)
    {
        builder.ToTable("AssignmentEmailDeliveries");
        builder.HasKey(x => new { x.TenantId, x.AssignmentId });
        builder.Property(x => x.TenantId).HasMaxLength(64);
        builder.Property(x => x.Attempts).IsConcurrencyToken();
    }
}

using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Villsource.BuzMag.Workflows.Domain.Tasks;

namespace Villsource.BuzMag.Workflows.Data.Configurations;

public sealed class UserActionLogConfiguration : IEntityTypeConfiguration<UserActionLog>
{
    public void Configure(EntityTypeBuilder<UserActionLog> builder)
    {
        ArgumentNullException.ThrowIfNull(builder);

        builder.ToTable("UserActionLogs");
        builder.Property<string>("TenantId").HasMaxLength(64);
        builder.HasIndex("TenantId", "TaskId", "OccurredAtUtc");
        builder.HasIndex("TenantId", "InstanceId", "OccurredAtUtc");
        builder.HasIndex("TenantId", "ActorId", "OccurredAtUtc");
        builder.HasIndex("TenantId", "AttemptId");
    }
}

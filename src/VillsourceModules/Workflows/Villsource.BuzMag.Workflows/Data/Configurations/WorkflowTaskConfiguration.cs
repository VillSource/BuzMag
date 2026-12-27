using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Villsource.BuzMag.Workflows.Domain.Tasks;
using Villsource.Tool.UniqueKey;

namespace Villsource.BuzMag.Workflows.Data.Configurations;

public sealed class WorkflowTaskConfiguration : IEntityTypeConfiguration<WorkflowTask>
{
    public void Configure(EntityTypeBuilder<WorkflowTask> builder)
    {
        ArgumentNullException.ThrowIfNull(builder);

        builder.Property(x => x.ReferenceId).HasMaxLength(VillsourceId.KeySizes).IsRequired();
        builder.HasIndex(x => x.ReferenceId).IsUnique();
        builder.ToTable("TaskAssignments");
        builder.HasOne<WorkflowDocumentTask>().WithMany().HasForeignKey(t => t.DocumentTaskId).OnDelete(DeleteBehavior.Restrict);
        builder.Property(x => x.DocumentSnapshot).HasColumnType("jsonb");
        builder.Property(x => x.Revision).IsConcurrencyToken();
        builder.Property<string>("TenantId").HasMaxLength(64);
        builder.HasIndex("TenantId", "InstanceId", "ActivityExecutionId").IsUnique();
        builder.HasIndex("TenantId", "AssigneeUserId", "Status", "CreatedAtUtc");
        builder.HasIndex("TenantId", "OwnerUserId", "CreatedAtUtc");
        builder.HasIndex("TenantId", "InitiatorUserId", "CreatedAtUtc");
        builder.HasIndex("TenantId", "SourceName", "ObjectType", "DocumentId");
        builder.HasIndex("TenantId", "Status", "Id");
    }
}

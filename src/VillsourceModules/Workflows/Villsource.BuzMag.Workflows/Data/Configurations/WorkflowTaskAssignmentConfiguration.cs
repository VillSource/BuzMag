using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Villsource.BuzMag.Workflows.Domain.Tasks;
using Villsource.Tool.UniqueKey;

namespace Villsource.BuzMag.Workflows.Data.Configurations;

public sealed class WorkflowTaskAssignmentConfiguration : IEntityTypeConfiguration<WorkflowTaskAssignment>
{
    public void Configure(EntityTypeBuilder<WorkflowTaskAssignment> builder)
    {
        ArgumentNullException.ThrowIfNull(builder);

        builder.Property(x => x.ReferenceId).HasMaxLength(VillsourceId.KeySizes).IsRequired();
        builder.HasIndex(x => x.ReferenceId).IsUnique();
        builder.ToTable("WorkflowTaskAssignments");
        builder.HasOne(a => a.WorkflowTask)
            .WithMany(t => t.Assignments)
            .HasForeignKey(a => a.WorkflowTaskId)
            .OnDelete(DeleteBehavior.Restrict);
        builder.Property(x => x.DocumentSnapshot).HasColumnType("jsonb");
        builder.Property(x => x.Revision).IsConcurrencyToken();
        builder.Property<string>("TenantId").HasMaxLength(64);
        builder.HasIndex("TenantId", "InstanceId", "ActivityExecutionId").IsUnique();
        builder.HasIndex("TenantId", "AssigneeUserId", "Status", "CreatedAtUtc");
        builder.HasIndex("TenantId", "Status", "Id");
    }
}

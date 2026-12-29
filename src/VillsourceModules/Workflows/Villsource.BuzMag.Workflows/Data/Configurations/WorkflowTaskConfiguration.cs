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
        builder.ToTable("WorkflowTasks");
        builder.Property<string>("TenantId").HasMaxLength(64);
        builder.HasIndex("TenantId", "SourceName", "ObjectType", "DocumentId");
        builder.HasIndex("TenantId", "OwnerUserId", "CreatedAtUtc");
        builder.Property(t => t.StartFailed).IsConcurrencyToken();
        builder.Property(t => t.ExecutionStatus).IsConcurrencyToken();
        builder.Property(t => t.BusinessRevision).IsConcurrencyToken();
        builder.Property(t => t.CancelledAtUtc).IsConcurrencyToken();
        builder.HasIndex("TenantId", "OwnerUserId", "InitiatorUserId", "CorrelationId", "SourceName", "ObjectType")
            .IsUnique().HasDatabaseName("UX_WorkflowTasks_Document");
        builder.HasIndex("TenantId", "InstanceId");
        builder.HasIndex("TenantId", "InitiatorUserId", "CreatedAtUtc");
    }
}

using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Villsource.BuzMag.Workflows.Domain.Tasks;
using Villsource.Tool.UniqueKey;

namespace Villsource.BuzMag.Workflows.Data.Configurations;

public sealed class WorkflowDocumentTaskConfiguration : IEntityTypeConfiguration<WorkflowDocumentTask>
{
    public void Configure(EntityTypeBuilder<WorkflowDocumentTask> builder)
    {
        ArgumentNullException.ThrowIfNull(builder);

        builder.Property(x => x.ReferenceId).HasMaxLength(VillsourceId.KeySizes).IsRequired();
        builder.HasIndex(x => x.ReferenceId).IsUnique();
        builder.ToTable("Tasks");
        builder.Property<string>("TenantId").HasMaxLength(64);
        builder.Property(t => t.DocumentSnapshot).HasColumnType("jsonb");
        builder.Property(t => t.StartFailed).IsConcurrencyToken();
        builder.Property(t => t.ExecutionStatus).IsConcurrencyToken();
        builder.Property(t => t.BusinessRevision).IsConcurrencyToken();
        builder.Property(t => t.CancelledAtUtc).IsConcurrencyToken();
        builder.HasIndex("TenantId", "OwnerUserId", "InitiatorUserId", "CorrelationId", "SourceName", "ObjectType")
            .IsUnique().HasDatabaseName("UX_Tasks_Document");
        builder.HasIndex("TenantId", "InstanceId");
        builder.HasIndex("TenantId", "InitiatorUserId", "CreatedAtUtc");
    }
}

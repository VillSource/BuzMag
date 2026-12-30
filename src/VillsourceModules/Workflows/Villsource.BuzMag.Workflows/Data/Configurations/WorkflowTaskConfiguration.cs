using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Villsource.BuzMag.Workflows.Domain.WorkflowTasks;
using Villsource.Tool.UniqueKey;

namespace Villsource.BuzMag.Workflows.Data.Configurations;

public sealed class WorkflowTaskConfiguration : IEntityTypeConfiguration<WorkflowTask>
{
    public void Configure(EntityTypeBuilder<WorkflowTask> builder)
    {
        ArgumentNullException.ThrowIfNull(builder);

        builder.ToTable("WorkflowTasks");
        builder.HasKey(x => x.Id);
        builder.Property(x => x.Id).ValueGeneratedNever();

        builder.HasIndex(x => x.ReferenceId).IsUnique();
        builder.HasIndex(x => x.WorkflowInstanceId)
            .IsUnique()
            .HasFilter("\"IsDeleted\" = FALSE");
        builder.HasIndex(x => x.CorrelationId);
        builder.HasIndex(x => new { x.SourceName, x.ObjectType });
        builder.HasIndex(x => x.Anchor);
        builder.HasIndex(x => x.WorkflowDefinitionId);
        builder.HasIndex(x => x.Status);
        builder.HasIndex(x => x.StartedAtUtc);

        builder.Property(x => x.ReferenceId).HasMaxLength(VillsourceId.KeySizes).IsRequired();
        builder.Property(x => x.WorkflowDefinitionId).HasMaxLength(200).IsRequired();
        builder.Property(x => x.WorkflowVersion).IsRequired();
        builder.Property(x => x.WorkflowInstanceId).HasMaxLength(200).IsRequired();
        builder.Property(x => x.CorrelationId).HasMaxLength(200).IsRequired();
        builder.Property(x => x.SourceName).HasMaxLength(150).IsRequired();
        builder.Property(x => x.ObjectType).HasMaxLength(150).IsRequired();
        builder.Property(x => x.Anchor).HasMaxLength(200).IsRequired();
        builder.Property(x => x.Initiator).HasMaxLength(200);
        builder.Property(x => x.Context)
            .HasColumnName("ContextJson")
            .HasColumnType("jsonb");
        builder.Property(x => x.Status).HasMaxLength(50).IsRequired();
        builder.Property(x => x.StartedAtUtc).IsRequired();
    }
}

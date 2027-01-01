using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Villsource.BuzMag.Leave.Domain.Workflows;

namespace Villsource.BuzMag.Leave.Data.Configurations;

public sealed class LeaveWorkflowBindingConfiguration : IEntityTypeConfiguration<LeaveWorkflowBinding>
{
    public void Configure(EntityTypeBuilder<LeaveWorkflowBinding> builder)
    {
        ArgumentNullException.ThrowIfNull(builder);

        builder.ToTable("LeaveWorkflowBindings");
        builder.HasKey(x => x.Id);
        builder.Property(x => x.Id).ValueGeneratedNever();

        builder.HasIndex(x => x.ReferenceId).IsUnique();
        builder.HasIndex(x => new { x.TriggerKey, x.IsActive, x.LeaveTypeId, x.BranchRefId, x.Priority });

        builder.Property(x => x.ReferenceId).IsRequired();
        builder.Property(x => x.TriggerKey).IsRequired();
        builder.Property(x => x.WorkflowDefinitionId).IsRequired();
    }
}

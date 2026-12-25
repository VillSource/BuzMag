using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Villsource.BuzMag.Leave.Contracts.Constants;
using Villsource.BuzMag.Leave.Domain;
using Villsource.BuzMag.Leave.Domain.Workflows;
using Villsource.Tool.UniqueKey;

namespace Villsource.BuzMag.Leave.Data.Configurations;

public sealed class LeaveWorkflowExecutionConfiguration : IEntityTypeConfiguration<LeaveWorkflowExecution>
{
    public void Configure(EntityTypeBuilder<LeaveWorkflowExecution> builder)
    {
        ArgumentNullException.ThrowIfNull(builder);

        builder.ToTable("LeaveWorkflowExecutions");
        builder.HasKey(x => x.Id);
        builder.Property(x => x.Id).ValueGeneratedNever();

        builder.HasIndex(x => x.ReferenceId).IsUnique();
        builder.HasIndex(x => new { x.LeaveRequestId, x.AttemptNumber }).IsUnique();

        builder.Property(x => x.ReferenceId).HasMaxLength(VillsourceId.KeySizes).IsRequired();
        builder.Property(x => x.WorkflowDefinitionId).HasMaxLength(LeaveRules.MaxWorkflowDefinitionIdLength).IsRequired();
        builder.Property(x => x.WorkflowInstanceId).HasMaxLength(LeaveRules.MaxWorkflowInstanceIdLength);
        builder.Property(x => x.CorrelationId).HasMaxLength(LeaveRules.MaxCorrelationIdLength).IsRequired();
        builder.Property(x => x.InputPayloadJson).IsRequired();
        builder.Property(x => x.SubmittedBy).HasMaxLength(LeaveRules.MaxActorIdLength);
        builder.Property(x => x.DispatchStatus)
            .HasConversion(v => v.Key, v => WorkflowDispatchStatus.FromKey(v))
            .HasMaxLength(LeaveRules.MaxEnumKeyLength)
            .IsRequired();
        builder.Property(x => x.ErrorMessage).HasMaxLength(LeaveRules.MaxErrorMessageLength);
    }
}

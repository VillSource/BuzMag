using Finbuckle.MultiTenant.EntityFrameworkCore.Extensions;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Villsource.BuzMag.Approval.Domain;
using Villsource.BuzMag.Approval.Domain.Documents;
using Villsource.Tool.UniqueKey;

namespace Villsource.BuzMag.Approval.Data.Configurations;

public sealed class ApprovalStageConfiguration : IEntityTypeConfiguration<ApprovalStage>
{
    public void Configure(EntityTypeBuilder<ApprovalStage> builder)
    {
        ArgumentNullException.ThrowIfNull(builder);

        builder.ToTable("ApprovalStages");
        builder.HasKey(x => x.Id);
        builder.Property(x => x.Id).ValueGeneratedNever();

        builder.IsMultiTenant();
        builder.Property<string>("TenantId").HasMaxLength(64).IsRequired();

        // PostgreSQL xmin optimistic concurrency token.
        builder.Property<uint>("xmin").IsRowVersion();

        builder.Property(x => x.ReferenceId).HasMaxLength(VillsourceId.KeySizes).IsRequired();
        builder.Property(x => x.ApprovalDocumentId).IsRequired();
        builder.Property(x => x.StageOrder).IsRequired();
        builder.Property(x => x.StageName).HasMaxLength(ApprovalRules.MaxStageNameLength).IsRequired();
        builder.Property(x => x.Instructions).HasMaxLength(ApprovalRules.MaxInstructionsLength);
        builder.Property(x => x.Mode)
            .HasConversion<string>()
            .HasMaxLength(ApprovalRules.MaxEnumLength)
            .IsRequired();
        builder.Property(x => x.RequiredCount).IsRequired();
        builder.Property(x => x.RequiredPercent).HasPrecision(5, 2);
        builder.Property(x => x.ShortCircuitActions).HasColumnType("jsonb").IsRequired();
        builder.Property(x => x.AllowedActions).HasColumnType("jsonb").IsRequired();
        builder.Property(x => x.AllowWithdrawal).IsRequired();
        builder.Property(x => x.Status)
            .HasConversion<string>()
            .HasMaxLength(ApprovalRules.MaxEnumLength)
            .IsRequired();
        builder.Property(x => x.Outcome).HasMaxLength(ApprovalRules.MaxActionLength);
        builder.Property(x => x.BookmarkId).HasMaxLength(ApprovalRules.MaxWorkflowIdLength);
        builder.Property(x => x.OpenedAtUtc).IsRequired();
        builder.Property(x => x.DueAtUtc);
        builder.Property(x => x.CompletedAtUtc);

        builder.HasIndex("TenantId", nameof(ApprovalStage.ReferenceId)).IsUnique();
        builder.HasIndex(x => new { x.ApprovalDocumentId, x.StageOrder }).IsUnique();
        builder.HasIndex(x => new { x.ApprovalDocumentId, x.Status });
    }
}

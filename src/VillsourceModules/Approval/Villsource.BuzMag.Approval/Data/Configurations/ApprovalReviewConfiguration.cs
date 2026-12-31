using Finbuckle.MultiTenant.EntityFrameworkCore.Extensions;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Villsource.BuzMag.Approval.Domain;
using Villsource.BuzMag.Approval.Domain.Documents;
using Villsource.Tool.UniqueKey;

namespace Villsource.BuzMag.Approval.Data.Configurations;

public sealed class ApprovalReviewConfiguration : IEntityTypeConfiguration<ApprovalReview>
{
    public void Configure(EntityTypeBuilder<ApprovalReview> builder)
    {
        ArgumentNullException.ThrowIfNull(builder);

        builder.ToTable("ApprovalReviews");
        builder.HasKey(x => x.Id);
        builder.Property(x => x.Id).ValueGeneratedNever();

        builder.IsMultiTenant();
        builder.Property<string>("TenantId").HasMaxLength(64).IsRequired();

        // PostgreSQL xmin optimistic concurrency token.
        builder.Property<uint>("xmin").IsRowVersion();

        builder.Property(x => x.ReferenceId).HasMaxLength(VillsourceId.KeySizes).IsRequired();
        builder.Property(x => x.ApprovalDocumentId).IsRequired();
        builder.Property(x => x.ApprovalStageId).IsRequired();
        builder.Property(x => x.ReviewerUserId).HasMaxLength(ApprovalRules.MaxActorIdLength).IsRequired();
        builder.Property(x => x.ReviewerPersonRefId).HasMaxLength(ApprovalRules.MaxRefIdLength);
        builder.Property(x => x.ReviewerName).HasMaxLength(ApprovalRules.MaxActorNameLength).IsRequired();
        builder.Property(x => x.ResolvedByRule).HasMaxLength(ApprovalRules.MaxResolvedByRuleLength).IsRequired();
        builder.Property(x => x.DelegatedFromPersonRefId).HasMaxLength(ApprovalRules.MaxRefIdLength);
        builder.Property(x => x.DelegatedFromName).HasMaxLength(ApprovalRules.MaxActorNameLength);
        builder.Property(x => x.Status)
            .HasConversion<string>()
            .HasMaxLength(ApprovalRules.MaxEnumLength)
            .IsRequired();
        builder.Property(x => x.Decision).HasMaxLength(ApprovalRules.MaxActionLength);
        builder.Property(x => x.IsCustomAction).IsRequired();
        builder.Property(x => x.Comment).HasMaxLength(ApprovalRules.MaxCommentLength);
        builder.Property(x => x.ActionInput).HasColumnType("jsonb");
        builder.Property(x => x.ActionedByUserId).HasMaxLength(ApprovalRules.MaxActorIdLength);
        builder.Property(x => x.ActionedByPersonRefId).HasMaxLength(ApprovalRules.MaxRefIdLength);
        builder.Property(x => x.BookmarkIdOverride).HasMaxLength(ApprovalRules.MaxWorkflowIdLength);
        builder.Property(x => x.AssignedAtUtc).IsRequired();
        builder.Property(x => x.DueAtUtc);
        builder.Property(x => x.ReviewedAtUtc);

        builder.HasOne<ApprovalStage>()
            .WithMany()
            .HasForeignKey(x => x.ApprovalStageId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasIndex("TenantId", nameof(ApprovalReview.ReferenceId)).IsUnique();
        // Hot-path composite index for GET /inbox and API action permission checks.
        builder.HasIndex(
            "TenantId",
            nameof(ApprovalReview.ReviewerUserId),
            nameof(ApprovalReview.Status),
            nameof(ApprovalReview.AssignedAtUtc));
        builder.HasIndex(x => new { x.ApprovalDocumentId, x.Status });
        builder.HasIndex(x => new { x.ApprovalStageId, x.Status });
    }
}

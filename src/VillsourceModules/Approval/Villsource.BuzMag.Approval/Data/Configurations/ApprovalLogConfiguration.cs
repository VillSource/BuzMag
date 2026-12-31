using Finbuckle.MultiTenant.EntityFrameworkCore.Extensions;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Villsource.BuzMag.Approval.Domain;
using Villsource.BuzMag.Approval.Domain.Documents;

namespace Villsource.BuzMag.Approval.Data.Configurations;

public sealed class ApprovalLogConfiguration : IEntityTypeConfiguration<ApprovalLog>
{
    public void Configure(EntityTypeBuilder<ApprovalLog> builder)
    {
        ArgumentNullException.ThrowIfNull(builder);

        builder.ToTable("ApprovalLogs");
        builder.HasKey(x => x.Id);
        builder.Property(x => x.Id).ValueGeneratedNever();

        builder.IsMultiTenant();
        builder.Property<string>("TenantId").HasMaxLength(64).IsRequired();

        builder.Property(x => x.ApprovalDocumentId).IsRequired();
        builder.Property(x => x.ApprovalStageId);
        builder.Property(x => x.ApprovalReviewId);
        builder.Property(x => x.SequenceNo).IsRequired();
        builder.Property(x => x.EventType)
            .HasConversion<string>()
            .HasMaxLength(ApprovalRules.MaxEnumLength)
            .IsRequired();
        builder.Property(x => x.Action).HasMaxLength(ApprovalRules.MaxActionLength);
        builder.Property(x => x.ActorUserId).HasMaxLength(ApprovalRules.MaxActorIdLength);
        builder.Property(x => x.ActorPersonRefId).HasMaxLength(ApprovalRules.MaxRefIdLength);
        builder.Property(x => x.ActorName).HasMaxLength(ApprovalRules.MaxActorNameLength);
        builder.Property(x => x.OnBehalfOfPersonRefId).HasMaxLength(ApprovalRules.MaxRefIdLength);
        builder.Property(x => x.Comment).HasMaxLength(ApprovalRules.MaxCommentLength);
        builder.Property(x => x.Data).HasColumnType("jsonb");
        builder.Property(x => x.OccurredAtUtc).IsRequired();

        builder.HasIndex(x => new { x.ApprovalDocumentId, x.SequenceNo }).IsUnique();
        builder.HasIndex(x => new { x.ApprovalDocumentId, x.OccurredAtUtc });
    }
}

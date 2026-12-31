using Finbuckle.MultiTenant.EntityFrameworkCore.Extensions;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Villsource.BuzMag.Approval.Domain;
using Villsource.BuzMag.Approval.Domain.Documents;
using Villsource.Tool.UniqueKey;

namespace Villsource.BuzMag.Approval.Data.Configurations;

public sealed class ApprovalDocumentConfiguration : IEntityTypeConfiguration<ApprovalDocument>
{
    public void Configure(EntityTypeBuilder<ApprovalDocument> builder)
    {
        ArgumentNullException.ThrowIfNull(builder);

        ConfigureTableAndKeys(builder);
        ConfigureScalarProperties(builder);
        ConfigureIndexes(builder);
        ConfigureNavigations(builder);
    }

    private static void ConfigureTableAndKeys(EntityTypeBuilder<ApprovalDocument> builder)
    {
        builder.ToTable("ApprovalDocuments");
        builder.HasKey(x => x.Id);
        builder.Property(x => x.Id).ValueGeneratedNever();

        // Explicit tenant opt-in so TenantId is the leading column in composite unique/query indexes.
        builder.IsMultiTenant();
        builder.Property<string>("TenantId").HasMaxLength(64).IsRequired();

        // PostgreSQL xmin optimistic concurrency token.
        builder.Property<uint>("xmin").IsRowVersion();
    }

    private static void ConfigureScalarProperties(EntityTypeBuilder<ApprovalDocument> builder)
    {
        builder.Property(x => x.ReferenceId).HasMaxLength(VillsourceId.KeySizes).IsRequired();
        builder.Property(x => x.Source).HasMaxLength(ApprovalRules.MaxSourceLength).IsRequired();
        builder.Property(x => x.DocumentType).HasMaxLength(ApprovalRules.MaxDocTypeLength).IsRequired();
        builder.Property(x => x.DocumentNo).HasMaxLength(ApprovalRules.MaxDocNoLength).IsRequired();
        builder.Property(x => x.SourceDocumentRefId).HasMaxLength(ApprovalRules.MaxRefIdLength);
        builder.Property(x => x.SourceUrl).HasMaxLength(ApprovalRules.MaxUrlLength);
        builder.Property(x => x.AttemptNo).IsRequired();
        builder.Property(x => x.Title).HasMaxLength(ApprovalRules.MaxTitleLength).IsRequired();

        builder.Property(x => x.AnchorPersonRefId).HasMaxLength(ApprovalRules.MaxRefIdLength).IsRequired();
        builder.Property(x => x.AnchorUserId).HasMaxLength(ApprovalRules.MaxActorIdLength);
        builder.Property(x => x.AnchorName).HasMaxLength(ApprovalRules.MaxActorNameLength);

        builder.Property(x => x.InitiatorPersonRefId).HasMaxLength(ApprovalRules.MaxRefIdLength);
        builder.Property(x => x.InitiatorUserId).HasMaxLength(ApprovalRules.MaxActorIdLength).IsRequired();
        builder.Property(x => x.InitiatorName).HasMaxLength(ApprovalRules.MaxActorNameLength);
        builder.Property(x => x.IsOnBehalf).IsRequired();

        builder.Property(x => x.Payload).HasColumnType("jsonb").IsRequired();
        builder.Property(x => x.Status)
            .HasConversion<string>()
            .HasMaxLength(ApprovalRules.MaxEnumLength)
            .IsRequired();
        builder.Property(x => x.BusinessStatus).HasMaxLength(ApprovalRules.MaxStatusLength);
        builder.Property(x => x.CurrentStageName).HasMaxLength(ApprovalRules.MaxStageNameLength);

        builder.Property(x => x.FinalOutcome).HasMaxLength(ApprovalRules.MaxActionLength);
        builder.Property(x => x.FinalActorUserId).HasMaxLength(ApprovalRules.MaxActorIdLength);
        builder.Property(x => x.FinalActorPersonRefId).HasMaxLength(ApprovalRules.MaxRefIdLength);
        builder.Property(x => x.FinalComment).HasMaxLength(ApprovalRules.MaxCommentLength);
        builder.Property(x => x.ResultPayload).HasColumnType("jsonb");

        builder.Property(x => x.WorkflowDefinitionId).HasMaxLength(ApprovalRules.MaxWorkflowIdLength).IsRequired();
        builder.Property(x => x.WorkflowInstanceId).HasMaxLength(ApprovalRules.MaxWorkflowIdLength).IsRequired();
        builder.Property(x => x.SubmittedAtUtc).IsRequired();
        builder.Property(x => x.CompletedAtUtc);
        builder.Property(x => x.NextLogSequenceNo).IsRequired();
    }

    private static void ConfigureIndexes(EntityTypeBuilder<ApprovalDocument> builder)
    {
        builder.HasIndex("TenantId", nameof(ApprovalDocument.ReferenceId)).IsUnique();

        builder.HasIndex(
                "TenantId",
                nameof(ApprovalDocument.Source),
                nameof(ApprovalDocument.DocumentType),
                nameof(ApprovalDocument.DocumentNo),
                nameof(ApprovalDocument.AttemptNo))
            .IsUnique()
            .HasFilter("\"IsDeleted\" = FALSE");

        // Prevent two concurrent active approval workflows for the same business document.
        builder.HasIndex(
                "TenantId",
                nameof(ApprovalDocument.Source),
                nameof(ApprovalDocument.DocumentType),
                nameof(ApprovalDocument.DocumentNo))
            .IsUnique()
            .HasDatabaseName("ux_approval_documents_active_source_doc")
            .HasFilter("\"Status\" IN ('Submitted', 'InReview') AND \"IsDeleted\" = FALSE");

        builder.HasIndex("TenantId", nameof(ApprovalDocument.InitiatorUserId));
        builder.HasIndex("TenantId", nameof(ApprovalDocument.AnchorUserId));
        builder.HasIndex("TenantId", nameof(ApprovalDocument.AnchorPersonRefId));
        builder.HasIndex("TenantId", nameof(ApprovalDocument.WorkflowInstanceId));
    }

    private static void ConfigureNavigations(EntityTypeBuilder<ApprovalDocument> builder)
    {
        builder.Ignore(x => x.IsTerminal);

        builder.HasMany(x => x.Stages)
            .WithOne()
            .HasForeignKey(x => x.ApprovalDocumentId)
            .OnDelete(DeleteBehavior.Cascade);
        builder.Navigation(x => x.Stages).UsePropertyAccessMode(PropertyAccessMode.Field);

        builder.HasMany(x => x.Reviews)
            .WithOne()
            .HasForeignKey(x => x.ApprovalDocumentId)
            .OnDelete(DeleteBehavior.Cascade);
        builder.Navigation(x => x.Reviews).UsePropertyAccessMode(PropertyAccessMode.Field);

        builder.HasMany(x => x.Logs)
            .WithOne()
            .HasForeignKey(x => x.ApprovalDocumentId)
            .OnDelete(DeleteBehavior.Cascade);
        builder.Navigation(x => x.Logs).UsePropertyAccessMode(PropertyAccessMode.Field);
    }
}

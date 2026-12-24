using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Villsource.FSH.Modules.People.Domain.Persons;
using Villsource.FSH.Modules.People.Domain.Transactions;
using Villsource.Tool.UniqueKey;

namespace Villsource.FSH.Modules.People.Data.Configurations;

public sealed class WorkforceTransactionConfiguration : IEntityTypeConfiguration<WorkforceTransaction>
{
    public void Configure(EntityTypeBuilder<WorkforceTransaction> builder)
    {
        ArgumentNullException.ThrowIfNull(builder);

        builder.ToTable("WorkforceTransactions");
        builder.HasKey(x => x.Id);
        builder.Property(x => x.Id).ValueGeneratedNever();

        builder.HasIndex(x => x.ReferenceId).IsUnique();
        builder.HasIndex(x => x.RecordedOnUtc);
        builder.HasIndex(x => new { x.PersonId, x.EffectiveDateUtc, x.RecordedOnUtc });
        builder.HasIndex(x => new { x.PersonRefId, x.EffectiveDateUtc, x.RecordedOnUtc });
        builder.HasIndex(x => new { x.WorkRelationshipId, x.EffectiveDateUtc });
        builder.HasIndex(x => new { x.WorkRelationshipRefId, x.RecordedOnUtc })
            .HasFilter("\"WorkRelationshipRefId\" IS NOT NULL");
        builder.HasIndex(x => new { x.LegalEntityRefId, x.RecordedOnUtc })
            .HasFilter("\"LegalEntityRefId\" IS NOT NULL");
        builder.HasIndex(x => new { x.LifecycleState, x.EffectiveDateUtc });

        builder.Property(x => x.ReferenceId).HasMaxLength(VillsourceId.KeySizes).IsRequired();
        builder.Property(x => x.PersonRefId).HasMaxLength(VillsourceId.KeySizes).IsRequired();
        builder.Property(x => x.WorkRelationshipRefId).HasMaxLength(VillsourceId.KeySizes);
        builder.Property(x => x.LegalEntityRefId).HasMaxLength(VillsourceId.KeySizes);
        builder.Property(x => x.ActionType).HasMaxLength(60).IsRequired();
        builder.Property(x => x.LifecycleState).HasMaxLength(32).IsRequired();
        builder.Property(x => x.ReasonCode).HasMaxLength(WorkforceTransactionRules.MaxReasonCodeLength);
        builder.Property(x => x.Summary).HasMaxLength(WorkforceTransactionRules.MaxSummaryLength).IsRequired();
        builder.Property(x => x.Notes).HasMaxLength(WorkforceTransactionRules.MaxNotesLength);
        builder.Property(x => x.SourceChannel).HasMaxLength(32).IsRequired();
        builder.Property(x => x.SourceDocumentRef).HasMaxLength(WorkforceTransactionRules.MaxSourceDocumentRefLength);
        builder.Property(x => x.InitiatedByUserId).HasMaxLength(PersonRules.MaxUserIdLength);
        builder.Property(x => x.ApprovedByUserId).HasMaxLength(PersonRules.MaxUserIdLength);
        builder.Property(x => x.CorrectionOfTransactionRefId).HasMaxLength(VillsourceId.KeySizes);
        builder.Property(x => x.BeforeSnapshotJson).HasColumnType("jsonb");
        builder.Property(x => x.AfterSnapshotJson).HasColumnType("jsonb");
    }
}

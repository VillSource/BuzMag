using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Villsource.FSH.Modules.People.Domain.CostAllocations;
using Villsource.FSH.Modules.People.Domain.Persons;
using Villsource.FSH.Modules.People.Domain.PositionAssignments;
using Villsource.FSH.Modules.People.Domain.Transactions;
using Villsource.FSH.Modules.People.Domain.WorkRelationships;
using Villsource.ObjectValue;
using Villsource.Tool.UniqueKey;

namespace Villsource.FSH.Modules.People.Data.Configurations;

public sealed class PersonConfiguration : IEntityTypeConfiguration<Person>
{
    public void Configure(EntityTypeBuilder<Person> builder)
    {
        ArgumentNullException.ThrowIfNull(builder);

        builder.ToTable("Persons");
        builder.HasKey(p => p.Id);
        builder.Property(p => p.Id).ValueGeneratedNever();

        builder.Ignore(p => p.FullName);
        builder.Ignore(p => p.InternationalFullName);

        builder.HasIndex(p => p.ReferenceId).IsUnique();
        builder.HasIndex(p => p.UserId)
            .IsUnique()
            .HasFilter("\"UserId\" IS NOT NULL AND \"IsDeleted\" = FALSE");
        builder.HasIndex(p => p.PrimaryWorkEmail)
            .HasFilter("\"IsDeleted\" = FALSE");
        builder.HasIndex(p => new { p.IsActive, p.LastName, p.FirstName })
            .HasFilter("\"IsDeleted\" = FALSE");

        builder.Property(p => p.ReferenceId).HasMaxLength(VillsourceId.KeySizes).IsRequired();
        builder.Property(p => p.UserId).HasMaxLength(PersonRules.MaxUserIdLength);
        builder.Property(p => p.Title).HasMaxLength(PersonRules.MaxTitleLength).IsRequired();
        builder.Property(p => p.FirstName).HasMaxLength(PersonRules.MaxNameLength).IsRequired();
        builder.Property(p => p.MiddleName).HasMaxLength(PersonRules.MaxNameLength);
        builder.Property(p => p.LastName).HasMaxLength(PersonRules.MaxNameLength).IsRequired();
        builder.Property(p => p.InternationalTitle).HasMaxLength(PersonRules.MaxTitleLength).IsRequired();
        builder.Property(p => p.InternationalFirstName).HasMaxLength(PersonRules.MaxNameLength).IsRequired();
        builder.Property(p => p.InternationalMiddleName).HasMaxLength(PersonRules.MaxNameLength);
        builder.Property(p => p.InternationalLastName).HasMaxLength(PersonRules.MaxNameLength).IsRequired();
        builder.Property(p => p.Nickname).HasMaxLength(PersonRules.MaxNicknameLength);

        builder.Property(p => p.PrimaryWorkEmail).HasMaxLength(PersonRules.MaxEmailLength).IsRequired();
        builder.Property(p => p.PersonalEmail).HasMaxLength(PersonRules.MaxEmailLength);
        builder.Property(p => p.WorkPhone).HasMaxLength(PersonRules.MaxPhoneLength);
        builder.Property(p => p.MobilePhone).HasMaxLength(PersonRules.MaxPhoneLength);
        builder.Property(p => p.AvatarFileRefId).HasMaxLength(PersonRules.MaxFileRefLength);
        builder.Property(p => p.Gender).HasMaxLength(32).IsRequired();
        builder.Property(p => p.NationalityCode).HasMaxLength(PersonRules.CountryCodeLength);

        builder.OwnsOne(p => p.CurrentAddress, address =>
        {
            address.Property(a => a.HouseNo).HasMaxLength(50).HasColumnName("CurrentAddress_HouseNo");
            address.Property(a => a.Building).HasMaxLength(100).HasColumnName("CurrentAddress_Building");
            address.Property(a => a.Moo).HasMaxLength(10).HasColumnName("CurrentAddress_Moo");
            address.Property(a => a.Soi).HasMaxLength(100).HasColumnName("CurrentAddress_Soi");
            address.Property(a => a.Road).HasMaxLength(100).HasColumnName("CurrentAddress_Road");
            address.Property(a => a.SubDistrict).HasMaxLength(100).HasColumnName("CurrentAddress_SubDistrict");
            address.Property(a => a.District).HasMaxLength(100).HasColumnName("CurrentAddress_District");
            address.Property(a => a.Province).HasMaxLength(100).HasColumnName("CurrentAddress_Province");
            address.Property(a => a.PostalCode).HasMaxLength(10).HasColumnName("CurrentAddress_PostalCode");
            address.Property(a => a.Country).HasMaxLength(50).HasColumnName("CurrentAddress_Country");
            address.Property(a => a.RawAddress).HasMaxLength(500).HasColumnName("CurrentAddress_RawAddress");
        });

        builder.HasMany(p => p.NameHistory)
            .WithOne()
            .HasForeignKey(n => n.PersonId)
            .OnDelete(DeleteBehavior.Cascade);
        builder.Navigation(p => p.NameHistory).UsePropertyAccessMode(PropertyAccessMode.Field);

        builder.HasMany(p => p.Identifications)
            .WithOne()
            .HasForeignKey(i => i.PersonId)
            .OnDelete(DeleteBehavior.Cascade);
        builder.Navigation(p => p.Identifications).UsePropertyAccessMode(PropertyAccessMode.Field);

        builder.HasMany(p => p.EmergencyContacts)
            .WithOne()
            .HasForeignKey(e => e.PersonId)
            .OnDelete(DeleteBehavior.Cascade);
        builder.Navigation(p => p.EmergencyContacts).UsePropertyAccessMode(PropertyAccessMode.Field);
    }
}

public sealed class PersonNameHistoryConfiguration : IEntityTypeConfiguration<PersonNameHistory>
{
    public void Configure(EntityTypeBuilder<PersonNameHistory> builder)
    {
        ArgumentNullException.ThrowIfNull(builder);

        builder.ToTable("PersonNameHistories");
        builder.HasKey(x => x.Id);
        builder.Property(x => x.Id).ValueGeneratedNever();

        builder.Ignore(x => x.FullName);
        builder.Ignore(x => x.InternationalFullName);

        builder.HasIndex(x => x.ReferenceId).IsUnique();
        builder.HasIndex(x => new { x.PersonId, x.EffectiveFrom, x.EffectiveTo })
            .HasFilter("\"IsDeleted\" = FALSE");

        builder.Property(x => x.ReferenceId).HasMaxLength(VillsourceId.KeySizes).IsRequired();
        builder.Property(x => x.Title).HasMaxLength(PersonRules.MaxTitleLength).IsRequired();
        builder.Property(x => x.FirstName).HasMaxLength(PersonRules.MaxNameLength).IsRequired();
        builder.Property(x => x.MiddleName).HasMaxLength(PersonRules.MaxNameLength);
        builder.Property(x => x.LastName).HasMaxLength(PersonRules.MaxNameLength).IsRequired();
        builder.Property(x => x.InternationalTitle).HasMaxLength(PersonRules.MaxTitleLength).IsRequired();
        builder.Property(x => x.InternationalFirstName).HasMaxLength(PersonRules.MaxNameLength).IsRequired();
        builder.Property(x => x.InternationalMiddleName).HasMaxLength(PersonRules.MaxNameLength);
        builder.Property(x => x.InternationalLastName).HasMaxLength(PersonRules.MaxNameLength).IsRequired();
        builder.Property(x => x.ChangeReason).HasMaxLength(PersonRules.MaxReasonLength);
    }
}

public sealed class PersonIdentificationConfiguration : IEntityTypeConfiguration<PersonIdentification>
{
    public void Configure(EntityTypeBuilder<PersonIdentification> builder)
    {
        ArgumentNullException.ThrowIfNull(builder);

        builder.ToTable("PersonIdentifications");
        builder.HasKey(x => x.Id);
        builder.Property(x => x.Id).ValueGeneratedNever();

        builder.HasIndex(x => x.ReferenceId).IsUnique();
        builder.HasIndex(x => new { x.PersonId, x.IdentificationType })
            .HasFilter("\"IsDeleted\" = FALSE");

        builder.Property(x => x.ReferenceId).HasMaxLength(VillsourceId.KeySizes).IsRequired();
        builder.Property(x => x.IdentificationType).HasMaxLength(40).IsRequired();
        builder.Property(x => x.IssuingCountryCode).HasMaxLength(PersonRules.CountryCodeLength).IsRequired();
        builder.Property(x => x.DocumentNumber).HasMaxLength(PersonRules.MaxDocumentNumberLength).IsRequired();
        builder.Property(x => x.AttachmentFileRefId).HasMaxLength(PersonRules.MaxFileRefLength);
    }
}

public sealed class EmergencyContactConfiguration : IEntityTypeConfiguration<EmergencyContact>
{
    public void Configure(EntityTypeBuilder<EmergencyContact> builder)
    {
        ArgumentNullException.ThrowIfNull(builder);

        builder.ToTable("EmergencyContacts");
        builder.HasKey(x => x.Id);
        builder.Property(x => x.Id).ValueGeneratedNever();

        builder.HasIndex(x => x.ReferenceId).IsUnique();
        builder.HasIndex(x => new { x.PersonId, x.PriorityOrder })
            .HasFilter("\"IsDeleted\" = FALSE");

        builder.Property(x => x.ReferenceId).HasMaxLength(VillsourceId.KeySizes).IsRequired();
        builder.Property(x => x.ContactName).HasMaxLength(PersonRules.MaxNameLength).IsRequired();
        builder.Property(x => x.Relationship).HasMaxLength(PersonRules.MaxRelationshipLength).IsRequired();
        builder.Property(x => x.PrimaryPhone).HasMaxLength(PersonRules.MaxPhoneLength).IsRequired();
        builder.Property(x => x.SecondaryPhone).HasMaxLength(PersonRules.MaxPhoneLength);
    }
}

public sealed class WorkRelationshipConfiguration : IEntityTypeConfiguration<WorkRelationship>
{
    public void Configure(EntityTypeBuilder<WorkRelationship> builder)
    {
        ArgumentNullException.ThrowIfNull(builder);

        builder.ToTable("WorkRelationships");
        builder.HasKey(x => x.Id);
        builder.Property(x => x.Id).ValueGeneratedNever();

        builder.HasIndex(x => x.ReferenceId).IsUnique();
        builder.HasIndex(x => new { x.LegalEntityRefId, x.WorkerCode })
            .IsUnique()
            .HasFilter("\"IsDeleted\" = FALSE");
        builder.HasIndex(x => new { x.PersonId, x.IsActive })
            .HasFilter("\"IsDeleted\" = FALSE");
        builder.HasIndex(x => new { x.LegalEntityRefId, x.CurrentStatus, x.WorkerType })
            .HasFilter("\"IsDeleted\" = FALSE");

        builder.Property(x => x.ReferenceId).HasMaxLength(VillsourceId.KeySizes).IsRequired();
        builder.Property(x => x.LegalEntityRefId).HasMaxLength(VillsourceId.KeySizes).IsRequired();
        builder.Property(x => x.WorkerCode).HasMaxLength(WorkRelationshipRules.MaxWorkerCodeLength).IsRequired();
        builder.Property(x => x.WorkerType).HasMaxLength(40).IsRequired();
        builder.Property(x => x.EngagementCategory).HasMaxLength(40).IsRequired();
        builder.Property(x => x.AgencyVendorRefId).HasMaxLength(VillsourceId.KeySizes);
        builder.Property(x => x.CurrentStatus).HasMaxLength(40).IsRequired();
        builder.Property(x => x.TerminationCategory).HasMaxLength(50);
        builder.Property(x => x.TerminationReason).HasMaxLength(WorkRelationshipRules.MaxReasonLength);

        builder.HasOne(x => x.Person)
            .WithMany()
            .HasForeignKey(x => x.PersonId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasMany(x => x.Periods)
            .WithOne()
            .HasForeignKey(p => p.WorkRelationshipId)
            .OnDelete(DeleteBehavior.Cascade);
        builder.Navigation(x => x.Periods).UsePropertyAccessMode(PropertyAccessMode.Field);

        builder.HasMany(x => x.PositionAssignments)
            .WithOne()
            .HasForeignKey(a => a.WorkRelationshipId)
            .OnDelete(DeleteBehavior.Cascade);
        builder.Navigation(x => x.PositionAssignments).UsePropertyAccessMode(PropertyAccessMode.Field);

        builder.HasMany(x => x.CostAllocationSchedules)
            .WithOne()
            .HasForeignKey(s => s.WorkRelationshipId)
            .OnDelete(DeleteBehavior.Cascade);
        builder.Navigation(x => x.CostAllocationSchedules).UsePropertyAccessMode(PropertyAccessMode.Field);
    }
}

public sealed class WorkRelationshipPeriodConfiguration : IEntityTypeConfiguration<WorkRelationshipPeriod>
{
    public void Configure(EntityTypeBuilder<WorkRelationshipPeriod> builder)
    {
        ArgumentNullException.ThrowIfNull(builder);

        builder.ToTable("WorkRelationshipPeriods");
        builder.HasKey(x => x.Id);
        builder.Property(x => x.Id).ValueGeneratedNever();

        builder.HasIndex(x => x.ReferenceId).IsUnique();
        builder.HasIndex(x => new { x.WorkRelationshipId, x.EffectiveFrom, x.EffectiveTo })
            .HasFilter("\"IsDeleted\" = FALSE");

        builder.Property(x => x.ReferenceId).HasMaxLength(VillsourceId.KeySizes).IsRequired();
        builder.Property(x => x.Status).HasMaxLength(40).IsRequired();
        builder.Property(x => x.EngagementCategory).HasMaxLength(40).IsRequired();
        builder.Property(x => x.ReasonCode).HasMaxLength(WorkRelationshipRules.MaxReasonLength);
    }
}

public sealed class PositionAssignmentConfiguration : IEntityTypeConfiguration<PositionAssignment>
{
    public void Configure(EntityTypeBuilder<PositionAssignment> builder)
    {
        ArgumentNullException.ThrowIfNull(builder);

        builder.ToTable("PositionAssignments");
        builder.HasKey(x => x.Id);
        builder.Property(x => x.Id).ValueGeneratedNever();

        builder.HasIndex(x => x.ReferenceId).IsUnique();
        builder.HasIndex(x => new { x.PositionRefId, x.ConsumesHeadcount, x.EffectiveFrom, x.EffectiveTo })
            .HasFilter("\"IsDeleted\" = FALSE");
        builder.HasIndex(x => new { x.WorkRelationshipId, x.IsPrimary, x.EffectiveFrom, x.EffectiveTo })
            .HasFilter("\"IsDeleted\" = FALSE");
        builder.HasIndex(x => new { x.PersonId, x.EffectiveFrom, x.EffectiveTo })
            .HasFilter("\"IsDeleted\" = FALSE");

        builder.Property(x => x.ReferenceId).HasMaxLength(VillsourceId.KeySizes).IsRequired();
        builder.Property(x => x.LegalEntityRefId).HasMaxLength(VillsourceId.KeySizes).IsRequired();
        builder.Property(x => x.OrgUnitRefId).HasMaxLength(VillsourceId.KeySizes).IsRequired();
        builder.Property(x => x.PositionRefId).HasMaxLength(VillsourceId.KeySizes).IsRequired();
        builder.Property(x => x.PositionCode).HasMaxLength(PositionAssignmentRules.MaxCodeLength).IsRequired();
        builder.Property(x => x.PositionTitle).HasMaxLength(PositionAssignmentRules.MaxTitleLength).IsRequired();
        builder.Property(x => x.DefaultCostCenterRefId).HasMaxLength(VillsourceId.KeySizes);
        builder.Property(x => x.WorkLocationTaxBranchRefId).HasMaxLength(VillsourceId.KeySizes);
        builder.Property(x => x.AssignmentType).HasMaxLength(40).IsRequired();
        builder.Property(x => x.FtePercentage).HasPrecision(6, 2);
        builder.Property(x => x.Reason).HasMaxLength(PositionAssignmentRules.MaxReasonLength);
    }
}

public sealed class CostAllocationScheduleConfiguration : IEntityTypeConfiguration<CostAllocationSchedule>
{
    public void Configure(EntityTypeBuilder<CostAllocationSchedule> builder)
    {
        ArgumentNullException.ThrowIfNull(builder);

        builder.ToTable("CostAllocationSchedules");
        builder.HasKey(x => x.Id);
        builder.Property(x => x.Id).ValueGeneratedNever();

        builder.HasIndex(x => x.ReferenceId).IsUnique();
        builder.HasIndex(x => new { x.WorkRelationshipId, x.EffectiveFrom, x.EffectiveTo })
            .HasFilter("\"IsDeleted\" = FALSE");

        builder.Property(x => x.ReferenceId).HasMaxLength(VillsourceId.KeySizes).IsRequired();
        builder.Property(x => x.Reason).HasMaxLength(CostAllocationRules.MaxReasonLength);

        builder.HasMany(x => x.Lines)
            .WithOne()
            .HasForeignKey(l => l.ScheduleId)
            .OnDelete(DeleteBehavior.Cascade);
        builder.Navigation(x => x.Lines).UsePropertyAccessMode(PropertyAccessMode.Field);
    }
}

public sealed class CostAllocationLineConfiguration : IEntityTypeConfiguration<CostAllocationLine>
{
    public void Configure(EntityTypeBuilder<CostAllocationLine> builder)
    {
        ArgumentNullException.ThrowIfNull(builder);

        builder.ToTable("CostAllocationLines");
        builder.HasKey(x => x.Id);
        builder.Property(x => x.Id).ValueGeneratedNever();

        builder.HasIndex(x => new { x.ScheduleId, x.CostCenterRefId })
            .IsUnique()
            .HasFilter("\"IsDeleted\" = FALSE");

        builder.Property(x => x.CostCenterRefId).HasMaxLength(VillsourceId.KeySizes).IsRequired();
        builder.Property(x => x.CostCenterCode).HasMaxLength(CostAllocationRules.MaxCodeLength).IsRequired();
        builder.Property(x => x.Percentage).HasPrecision(6, 2);
    }
}

public sealed class WorkforceTransactionConfiguration : IEntityTypeConfiguration<WorkforceTransaction>
{
    public void Configure(EntityTypeBuilder<WorkforceTransaction> builder)
    {
        ArgumentNullException.ThrowIfNull(builder);

        builder.ToTable("WorkforceTransactions");
        builder.HasKey(x => x.Id);
        builder.Property(x => x.Id).ValueGeneratedNever();

        builder.HasIndex(x => x.ReferenceId).IsUnique();
        builder.HasIndex(x => new { x.PersonId, x.EffectiveDateUtc, x.RecordedOnUtc });
        builder.HasIndex(x => new { x.WorkRelationshipId, x.EffectiveDateUtc });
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

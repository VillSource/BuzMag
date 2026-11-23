using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Villsource.FSH.Modules.Employees.Domain.Contracts;
using Villsource.Tool.UniqueKey;

namespace Villsource.FSH.Modules.Employees.Data.Configurations;

public sealed class EmploymentContractConfiguration : IEntityTypeConfiguration<EmploymentContract>
{
    public void Configure(EntityTypeBuilder<EmploymentContract> builder)
    {
        ArgumentNullException.ThrowIfNull(builder);

        builder.ToTable("EmploymentContracts");
        builder.HasKey(c => c.Id);
        builder.Property(c => c.Id).ValueGeneratedNever();

        builder.HasIndex(c => c.ReferenceId).IsUnique();
        builder.HasIndex(c => new { c.LegalEntityRefId, c.ContractNumber })
            .IsUnique()
            .HasFilter("\"IsDeleted\" = FALSE");
        builder.HasIndex(c => new { c.EmployeeId, c.IsActive })
            .HasFilter("\"IsDeleted\" = FALSE");
        builder.HasIndex(c => new { c.EmploymentId, c.IsActive })
            .HasFilter("\"EmploymentId\" IS NOT NULL AND \"IsDeleted\" = FALSE");

        builder.Property(c => c.ReferenceId).HasMaxLength(VillsourceId.KeySizes).IsRequired();
        builder.Property(c => c.LegalEntityRefId).HasMaxLength(VillsourceId.KeySizes).IsRequired();
        builder.Property(c => c.ContractNumber).HasMaxLength(ContractRules.MaxContractNumberLength).IsRequired();
        builder.Property(c => c.ContractType).HasMaxLength(ContractRules.MaxEnumKeyLength).IsRequired();
        builder.Property(c => c.Status).HasMaxLength(ContractRules.MaxEnumKeyLength).IsRequired();
        builder.Property(c => c.BaseSalary).HasPrecision(18, 2);
        builder.Property(c => c.Currency).HasMaxLength(ContractRules.MaxCurrencyLength);
        builder.Property(c => c.PayFrequency).HasMaxLength(ContractRules.MaxEnumKeyLength).IsRequired();
        builder.Property(c => c.WorkSchedule).HasMaxLength(ContractRules.MaxWorkScheduleLength);
        builder.Property(c => c.WorkLocation).HasMaxLength(ContractRules.MaxWorkLocationLength);
        builder.Property(c => c.DocumentFileRefId).HasMaxLength(ContractRules.MaxDocumentFileRefIdLength);
        builder.Property(c => c.Notes).HasMaxLength(ContractRules.MaxNotesLength);
        builder.Property(c => c.TerminationReason).HasMaxLength(ContractRules.MaxTerminationReasonLength);
    }
}

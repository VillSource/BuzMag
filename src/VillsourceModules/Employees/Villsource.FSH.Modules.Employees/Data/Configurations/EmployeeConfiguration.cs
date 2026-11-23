using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Villsource.FSH.Modules.Employees.Domain.Employees;
using Villsource.Tool.UniqueKey;

namespace Villsource.FSH.Modules.Employees.Data.Configurations;

public sealed class EmployeeConfiguration : IEntityTypeConfiguration<Employee>
{
    public void Configure(EntityTypeBuilder<Employee> builder)
    {
        ArgumentNullException.ThrowIfNull(builder);

        builder.ToTable("Employees");
        builder.HasKey(e => e.Id);
        builder.Property(e => e.Id).ValueGeneratedNever();

        builder.HasIndex(e => e.ReferenceId).IsUnique();
        builder.HasIndex(e => new { e.LegalEntityRefId, e.EmployeeCode })
            .IsUnique()
            .HasFilter("\"IsDeleted\" = FALSE");
        builder.HasIndex(e => new { e.LegalEntityRefId, e.WorkEmail })
            .IsUnique()
            .HasFilter("\"IsDeleted\" = FALSE");
        builder.HasIndex(e => e.UserId)
            .IsUnique()
            .HasFilter("\"UserId\" IS NOT NULL AND \"IsDeleted\" = FALSE");
        builder.HasIndex(e => new { e.LegalEntityRefId, e.Status, e.IsActive })
            .HasFilter("\"IsDeleted\" = FALSE");

        builder.Property(e => e.ReferenceId).HasMaxLength(VillsourceId.KeySizes).IsRequired();
        builder.Property(e => e.LegalEntityRefId).HasMaxLength(VillsourceId.KeySizes).IsRequired();
        builder.Property(e => e.EmployeeCode).HasMaxLength(EmployeeRules.MaxEmployeeCodeLength).IsRequired();
        builder.Property(e => e.UserId).HasMaxLength(EmployeeRules.MaxUserIdLength);

        builder.Property(e => e.Title).HasMaxLength(EmployeeRules.MaxTitleLength).IsRequired();
        builder.Property(e => e.FirstName).HasMaxLength(EmployeeRules.MaxNameLength).IsRequired();
        builder.Property(e => e.MiddleName).HasMaxLength(EmployeeRules.MaxNameLength);
        builder.Property(e => e.LastName).HasMaxLength(EmployeeRules.MaxNameLength).IsRequired();
        builder.Property(e => e.InternationalTitle).HasMaxLength(EmployeeRules.MaxTitleLength).IsRequired();
        builder.Property(e => e.InternationalFirstName).HasMaxLength(EmployeeRules.MaxNameLength).IsRequired();
        builder.Property(e => e.InternationalMiddleName).HasMaxLength(EmployeeRules.MaxNameLength);
        builder.Property(e => e.InternationalLastName).HasMaxLength(EmployeeRules.MaxNameLength).IsRequired();
        builder.Property(e => e.Nickname).HasMaxLength(EmployeeRules.MaxNicknameLength);

        builder.Property(e => e.WorkEmail).HasMaxLength(EmployeeRules.MaxEmailLength).IsRequired();
        builder.Property(e => e.PersonalEmail).HasMaxLength(EmployeeRules.MaxEmailLength);
        builder.Property(e => e.WorkPhone).HasMaxLength(EmployeeRules.MaxPhoneLength);
        builder.Property(e => e.MobilePhone).HasMaxLength(EmployeeRules.MaxPhoneLength);
        builder.Property(e => e.AvatarUrl).HasMaxLength(EmployeeRules.MaxAvatarUrlLength);
        builder.OwnsOne(e => e.Address, address =>
        {
            address.Property(a => a.HouseNo).HasMaxLength(50).HasColumnName("Address_HouseNo");
            address.Property(a => a.Building).HasMaxLength(100).HasColumnName("Address_Building");
            address.Property(a => a.Moo).HasMaxLength(10).HasColumnName("Address_Moo");
            address.Property(a => a.Soi).HasMaxLength(100).HasColumnName("Address_Soi");
            address.Property(a => a.Road).HasMaxLength(100).HasColumnName("Address_Road");
            address.Property(a => a.SubDistrict).HasMaxLength(100).HasColumnName("Address_SubDistrict");
            address.Property(a => a.District).HasMaxLength(100).HasColumnName("Address_District");
            address.Property(a => a.Province).HasMaxLength(100).HasColumnName("Address_Province");
            address.Property(a => a.PostalCode).HasMaxLength(10).HasColumnName("Address_PostalCode");
            address.Property(a => a.Country).HasMaxLength(50).HasColumnName("Address_Country");
            address.Property(a => a.RawAddress).HasMaxLength(500).HasColumnName("Address_RawAddress");
        });

        builder.Property(e => e.Gender).HasMaxLength(EmployeeRules.MaxEnumKeyLength).IsRequired();
        builder.Property(e => e.Nationality).HasMaxLength(EmployeeRules.MaxNationalityLength);
        builder.Property(e => e.NationalId).HasMaxLength(EmployeeRules.MaxIdentityNumberLength);
        builder.Property(e => e.PassportNumber).HasMaxLength(EmployeeRules.MaxIdentityNumberLength);
        builder.Property(e => e.EmergencyContactName).HasMaxLength(EmployeeRules.MaxEmergencyContactNameLength);
        builder.Property(e => e.EmergencyContactRelationship).HasMaxLength(EmployeeRules.MaxEmergencyContactRelationshipLength);
        builder.Property(e => e.EmergencyContactPhone).HasMaxLength(EmployeeRules.MaxPhoneLength);

        builder.Property(e => e.EmploymentType).HasMaxLength(EmployeeRules.MaxEnumKeyLength).IsRequired();
        builder.Property(e => e.Status).HasMaxLength(EmployeeRules.MaxEnumKeyLength).IsRequired();
        builder.Property(e => e.TerminationReason).HasMaxLength(EmployeeRules.MaxTerminationReasonLength);

        builder.HasMany(e => e.Employments)
            .WithOne(a => a.Employee)
            .HasForeignKey(a => a.EmployeeId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.Navigation(e => e.Employments)
            .UsePropertyAccessMode(PropertyAccessMode.Field);

        builder.HasMany(e => e.Contracts)
            .WithOne(c => c.Employee)
            .HasForeignKey(c => c.EmployeeId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.Navigation(e => e.Contracts)
            .UsePropertyAccessMode(PropertyAccessMode.Field);
    }
}

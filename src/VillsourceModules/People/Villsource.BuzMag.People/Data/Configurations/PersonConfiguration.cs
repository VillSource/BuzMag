using Villsource.BuzMag.MasterData.Contracts.Constants;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Villsource.BuzMag.People.Domain.Persons;
using Villsource.Tool.UniqueKey;

namespace Villsource.BuzMag.People.Data.Configurations;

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
        builder.HasIndex(p => new { p.IsActive, p.InternationalLastName, p.InternationalFirstName })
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

using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Villsource.FSH.Modules.People.Domain.Persons;
using Villsource.Tool.UniqueKey;

namespace Villsource.FSH.Modules.People.Data.Configurations;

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

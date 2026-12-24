using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Villsource.FSH.Modules.People.Domain.Persons;
using Villsource.Tool.UniqueKey;

namespace Villsource.FSH.Modules.People.Data.Configurations;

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
        builder.HasIndex(x => x.SourceTransactionId)
            .HasFilter("\"SourceTransactionId\" IS NOT NULL AND \"IsDeleted\" = FALSE");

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

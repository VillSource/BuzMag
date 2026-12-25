using Villsource.BuzMag.MasterData.Contracts.Constants;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Villsource.BuzMag.People.Domain.Persons;
using Villsource.Tool.UniqueKey;

namespace Villsource.BuzMag.People.Data.Configurations;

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

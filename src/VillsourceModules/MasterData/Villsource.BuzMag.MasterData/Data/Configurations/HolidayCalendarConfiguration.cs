using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Villsource.BuzMag.MasterData.Domain.Holidays;
using Villsource.Tool.UniqueKey;

namespace Villsource.BuzMag.MasterData.Data.Configurations;

public sealed class HolidayCalendarConfiguration : IEntityTypeConfiguration<HolidayCalendar>
{
    public void Configure(EntityTypeBuilder<HolidayCalendar> builder)
    {
        ArgumentNullException.ThrowIfNull(builder);

        builder.ToTable("HolidayCalendars");
        builder.HasKey(x => x.Id);
        builder.Property(x => x.Id).ValueGeneratedNever();

        builder.HasIndex(x => x.ReferenceId).IsUnique();
        builder.HasIndex(x => x.Code).IsUnique().HasFilter("\"IsDeleted\" = FALSE");
        builder.HasIndex(x => new { x.CountryCode, x.IsActive });

        builder.Property(x => x.ReferenceId).HasMaxLength(VillsourceId.KeySizes).IsRequired();
        builder.Property(x => x.Code).HasMaxLength(40).IsRequired();
        builder.Property(x => x.Name).HasMaxLength(200).IsRequired();
        builder.Property(x => x.InternationalName).HasMaxLength(200).IsRequired();
        builder.Property(x => x.CountryCode).HasMaxLength(2).IsRequired();
        builder.Property(x => x.Description).HasMaxLength(500);

        builder.HasMany(x => x.Entries)
            .WithOne()
            .HasForeignKey(x => x.HolidayCalendarId)
            .OnDelete(DeleteBehavior.NoAction);

        builder.Navigation(x => x.Entries).UsePropertyAccessMode(PropertyAccessMode.Field);
    }
}

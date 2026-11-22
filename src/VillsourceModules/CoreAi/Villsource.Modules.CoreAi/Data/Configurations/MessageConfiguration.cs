using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Villsource.Modules.CoreAi.Contracts.Constaints;
using Villsource.Modules.CoreAi.Domain.Chats;
using Villsource.Tool.UniqueKey;

namespace Villsource.Modules.CoreAi.Data.Configurations;

public sealed class MessageConfiguration : IEntityTypeConfiguration<Message>
{
    public void Configure(EntityTypeBuilder<Message> builder)
    {
        ArgumentNullException.ThrowIfNull(builder);

        builder.ToTable("Messages");
        builder.HasKey(e => e.Id);
        builder.Property(e => e.Id).ValueGeneratedNever();

        builder.HasIndex(e => e.ReferenceId).IsUnique();
        builder.HasIndex(e => new { e.ChatId, e.Id });

        builder.Property(e => e.ReferenceId).HasMaxLength(VillsourceId.KeySizes).IsRequired();
        builder.Property(e => e.Type)
            .HasConversion(v => v.Key, v => MessageType.Get(v))
            .HasMaxLength(16)
            .IsRequired();
        builder.Property(e => e.Content).HasColumnType("text").IsRequired();
    }
}
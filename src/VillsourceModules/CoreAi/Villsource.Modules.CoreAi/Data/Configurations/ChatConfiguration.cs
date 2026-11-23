using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Villsource.Modules.CoreAi.Domain.Chats;
using Villsource.Tool.UniqueKey;

namespace Villsource.Modules.CoreAi.Data.Configurations;

public sealed class ChatConfiguration : IEntityTypeConfiguration<Chat>
{
    public void Configure(EntityTypeBuilder<Chat> builder)
    {
        ArgumentNullException.ThrowIfNull(builder);

        builder.ToTable("Chats");
        builder.HasKey(e => e.Id);
        builder.Property(e => e.Id).ValueGeneratedNever();

        builder.HasIndex(e => e.ReferenceId).IsUnique();

        builder.Property(e => e.ReferenceId).HasMaxLength(VillsourceId.KeySizes).IsRequired();
        builder.Property(e => e.Name).HasMaxLength(250).IsRequired();
        builder.Property(e => e.SummarizeContent).HasColumnType("text");

        builder.HasMany(e => e.Messages)
            .WithOne(m => m.Chat)
            .HasForeignKey(m => m.ChatId)
            .OnDelete(DeleteBehavior.NoAction);

        builder.Navigation(e => e.Messages)
            .UsePropertyAccessMode(PropertyAccessMode.Field);
    }
}
using FSH.Framework.Core.Domain;
using Villsource.Modules.CoreAi.Contracts.Constaints;
using Villsource.Tool.UniqueKey;

namespace Villsource.Modules.CoreAi.Domain.Chats;

public sealed partial class Message : BaseEntity<Guid>, IAuditableEntity, ISoftDeletable
{
    private Message() { }

    public string ReferenceId { get; } = VillsourceId.Key;
    public Guid ChatId { get; private set; }
    public Chat Chat { get; private set; } = null!;
    public MessageType Type { get; private set; } = null!;
    public string Content { get; private set; } = null!;

    internal static Message Create(Guid chatId, MessageType type, string content)
    {
        ArgumentNullException.ThrowIfNull(type);
        ArgumentException.ThrowIfNullOrWhiteSpace(content);

        return new Message { Id = Guid.CreateVersion7(), ChatId = chatId, Type = type, Content = content.Trim() };
    }

    internal void UpdateContent(string content)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(content);
        Content = content.Trim();
    }

    internal void Delete(string? deletedBy, DateTimeOffset deletedOnUtc)
    {
        if (IsDeleted)
        {
            return;
        }

        DeletedOnUtc = deletedOnUtc;
        DeletedBy = deletedBy;
        IsDeleted = true;
    }
}
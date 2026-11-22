using FSH.Framework.Core.Domain;
using Villsource.Modules.CoreAi.Contracts.Constaints;
using Villsource.Modules.CoreAi.Domain.Chats.Events;
using Villsource.Tool.UniqueKey;

namespace Villsource.Modules.CoreAi.Domain.Chats
{
    public sealed partial class Chat : AggregateRoot<Guid>, IAuditableEntity, ISoftDeletable
    {
        private readonly List<Message> _messages = [];

        private Chat() { }

        public string ReferenceId { get; } = VillsourceId.Key;
        public string Name { get; private set; } = null!;

        public Guid? SummarizeBeforeMessageId { get; private set; }
        public string? SummarizeContent { get; private set; }

        public IReadOnlyCollection<Message> Messages => _messages.AsReadOnly();

        public static Chat Create(string name, string? systemPrompt = null)
        {
            ArgumentException.ThrowIfNullOrWhiteSpace(name);

            var entity = new Chat { Id = Guid.CreateVersion7(), Name = name.Trim() };

            if (!string.IsNullOrWhiteSpace(systemPrompt))
            {
                entity._messages.Add(Message.Create(
                    chatId: entity.Id,
                    type: MessageType.System,
                    content: systemPrompt.Trim()));
            }

            entity.AddDomainEvent(DomainEvent.Create((id, ts) =>
                new ChatCreatedDomainEvent(
                    ChatId: entity.Id,
                    Name: entity.Name,
                    EventId: id,
                    OccurredOnUtc: ts)));

            return entity;
        }

        public void Rename(string name)
        {
            EnsureNotDeleted();
            ArgumentException.ThrowIfNullOrWhiteSpace(name);

            Name = name.Trim();

            AddDomainEvent(DomainEvent.Create((id, ts) =>
                new ChatRenamedDomainEvent(
                    ChatId: Id,
                    Name: Name,
                    EventId: id,
                    OccurredOnUtc: ts)));
        }

        public Message AddMessage(MessageType type, string content)
        {
            EnsureNotDeleted();
            ArgumentNullException.ThrowIfNull(type);
            ArgumentException.ThrowIfNullOrWhiteSpace(content);

            if (type == MessageType.System)
            {
                return SetSystemPrompt(content);
            }

            var message = Message.Create(chatId: Id, type: type, content: content.Trim());
            _messages.Add(message);
            return message;
        }

        public Message SetSystemPrompt(string content)
        {
            EnsureNotDeleted();
            ArgumentException.ThrowIfNullOrWhiteSpace(content);

            var existingSystem = _messages.FirstOrDefault(m => !m.IsDeleted && m.Type == MessageType.System);
            if (existingSystem is not null)
            {
                existingSystem.UpdateContent(content.Trim());
                return existingSystem;
            }

            var systemMessage = Message.Create(chatId: Id, type: MessageType.System, content: content.Trim());
            _messages.Add(systemMessage);
            return systemMessage;
        }

        public void UpdateSummary(Guid summarizeBeforeMessageId, string summarizeContent)
        {
            EnsureNotDeleted();
            if (summarizeBeforeMessageId == Guid.Empty)
            {
                throw new ArgumentException("SummarizeBeforeMessageId cannot be empty.",
                    nameof(summarizeBeforeMessageId));
            }

            ArgumentException.ThrowIfNullOrWhiteSpace(summarizeContent);

            SummarizeBeforeMessageId = summarizeBeforeMessageId;
            SummarizeContent = summarizeContent.Trim();

            AddDomainEvent(DomainEvent.Create((id, ts) =>
                new ChatSummaryUpdatedDomainEvent(
                    ChatId: Id,
                    SummarizeBeforeMessageId: summarizeBeforeMessageId,
                    EventId: id,
                    OccurredOnUtc: ts)));
        }

        public void ClearSummary()
        {
            EnsureNotDeleted();
            SummarizeBeforeMessageId = null;
            SummarizeContent = null;
        }

        public IReadOnlyList<ChatMessageView> GetChatHistory()
        {
            var activeOrdered = _messages
                .Where(m => !m.IsDeleted)
                .OrderBy(m => m.Id);

            if (SummarizeBeforeMessageId is null || string.IsNullOrWhiteSpace(SummarizeContent))
            {
                return [.. activeOrdered.Select(m => new ChatMessageView(m.Type, m.Content))];
            }

            var window = activeOrdered
                .Where(m => m.Type == MessageType.System || m.Id >= SummarizeBeforeMessageId.Value)
                .Select(m => new ChatMessageView(m.Type, m.Content));

            return ComposeHistory(orderedWindowMessages: window, summarizeContent: SummarizeContent);
        }

        public static IReadOnlyList<ChatMessageView> ComposeHistory(
            IEnumerable<ChatMessageView> orderedWindowMessages,
            string? summarizeContent)
        {
            var items = orderedWindowMessages as IReadOnlyList<ChatMessageView> ?? [.. orderedWindowMessages];

            if (string.IsNullOrWhiteSpace(summarizeContent))
            {
                return items;
            }

            var baseSystemPrompt = items.FirstOrDefault(m => m.Type == MessageType.System).Content;
            var mergedSystem = BuildSystemContentWithSummary(baseSystemPrompt, summarizeContent);

            return
            [
                new ChatMessageView(MessageType.System, mergedSystem),
                .. items.Where(m => m.Type != MessageType.System)
            ];
        }

        public void Delete(string? deletedBy = null)
        {
            if (IsDeleted)
            {
                return;
            }

            var now = DateTimeOffset.UtcNow;
            DeletedOnUtc = now;
            DeletedBy = deletedBy;
            IsDeleted = true;

            foreach (var message in _messages.Where(m => !m.IsDeleted))
            {
                message.Delete(deletedBy: deletedBy, deletedOnUtc: now);
            }

            AddDomainEvent(DomainEvent.Create((id, ts) =>
                new ChatDeletedDomainEvent(
                    ChatId: Id,
                    EventId: id,
                    OccurredOnUtc: ts)));
        }

        private static string BuildSystemContentWithSummary(string? baseSystemPrompt, string summary) =>
            string.IsNullOrWhiteSpace(baseSystemPrompt)
                ? $"""
                   ## Previous Conversation Summary
                   The following is a summary of earlier messages in this session. Use it as context to maintain continuity:
                   {summary}
                   """
                : $"""
                   {baseSystemPrompt}

                   ## Previous Conversation Summary
                   The following is a summary of earlier messages in this session. Use it as context to maintain continuity:
                   {summary}
                   """;

        private void EnsureNotDeleted()
        {
            if (IsDeleted)
            {
                throw new InvalidOperationException($"Chat '{Id}' has already been deleted.");
            }
        }
    }
}
using Villsource.Modules.CoreAi.Contracts.Constaints;

namespace Villsource.Modules.CoreAi.Domain.Chats;

public readonly record struct ChatMessageView(MessageType Type, string Content);
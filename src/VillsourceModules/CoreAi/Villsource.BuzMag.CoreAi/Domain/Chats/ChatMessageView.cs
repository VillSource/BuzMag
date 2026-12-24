using Villsource.BuzMag.CoreAi.Contracts.Constaints;

namespace Villsource.BuzMag.CoreAi.Domain.Chats;

public readonly record struct ChatMessageView(MessageType Type, string Content);
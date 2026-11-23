namespace Villsource.Modules.CoreAi.Contracts.v1.Chats.Dtos;

public sealed record ChatHistoryMessageDto(
    string Type,
    string Content);
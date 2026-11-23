namespace Villsource.Modules.CoreAi.Contracts.v1.Chats.Dtos;

public sealed record ChatStreamChunk(
    string EventType,
    string? Delta = null,
    string? MessageRefId = null);
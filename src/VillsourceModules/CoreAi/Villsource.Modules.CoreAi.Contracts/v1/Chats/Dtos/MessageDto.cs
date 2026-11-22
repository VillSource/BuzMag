namespace Villsource.Modules.CoreAi.Contracts.v1.Chats.Dtos;

public sealed record MessageDto(
    string RefId,
    string ChatRefId,
    string Type,
    string Content,
    DateTimeOffset CreatedOnUtc);
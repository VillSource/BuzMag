namespace Villsource.Modules.CoreAi.Contracts.v1.Chats.Dtos;

public sealed record ChatDetailDto(
    string RefId,
    string Name,
    string? SummarizeContent,
    IReadOnlyList<MessageDto> Messages,
    DateTimeOffset CreatedOnUtc,
    DateTimeOffset? LastModifiedOnUtc);
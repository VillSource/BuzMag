namespace Villsource.Modules.CoreAi.Contracts.v1.Chats.Dtos;

public sealed record ChatSummaryDto(
    string RefId,
    string Name,
    bool HasSummary,
    int MessageCount,
    DateTimeOffset CreatedOnUtc,
    DateTimeOffset? LastModifiedOnUtc);
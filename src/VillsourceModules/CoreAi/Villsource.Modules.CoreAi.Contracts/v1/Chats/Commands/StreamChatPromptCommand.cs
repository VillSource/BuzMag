using Mediator;
using Villsource.Modules.CoreAi.Contracts.v1.Chats.Dtos;

namespace Villsource.Modules.CoreAi.Contracts.v1.Chats.Commands;

public sealed record StreamChatPromptCommand(
    string ChatRefId,
    string Prompt,
    string? ModelRefId = null,
    string? Level = null,
    double? Temperature = null) : IRequest<IAsyncEnumerable<ChatStreamChunk>>;
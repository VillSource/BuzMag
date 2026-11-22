using Mediator;

namespace Villsource.Modules.CoreAi.Contracts.v1.Chats.Commands;

public sealed record CreateChatCommand(
    string Name,
    string? SystemPrompt = null) : IRequest<string>;
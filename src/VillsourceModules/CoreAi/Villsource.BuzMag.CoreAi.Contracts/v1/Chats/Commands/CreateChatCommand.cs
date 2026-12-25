using Mediator;

namespace Villsource.BuzMag.CoreAi.Contracts.v1.Chats.Commands;

public sealed record CreateChatCommand(
    string Name,
    string? SystemPrompt = null) : IRequest<string>;
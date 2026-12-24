using Mediator;

namespace Villsource.BuzMag.CoreAi.Contracts.v1.Chats.Commands;

public sealed record RenameChatCommand(
    string RefId,
    string Name) : IRequest<string>;
using Mediator;

namespace Villsource.BuzMag.CoreAi.Contracts.v1.Chats.Commands;

public sealed record AddChatMessageCommand(
    string ChatRefId,
    string Type,
    string Content) : IRequest<string>;
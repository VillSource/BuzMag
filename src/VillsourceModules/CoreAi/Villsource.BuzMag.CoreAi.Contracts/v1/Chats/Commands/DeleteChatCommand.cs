using Mediator;

namespace Villsource.BuzMag.CoreAi.Contracts.v1.Chats.Commands;

public sealed record DeleteChatCommand(string RefId) : IRequest<string>;
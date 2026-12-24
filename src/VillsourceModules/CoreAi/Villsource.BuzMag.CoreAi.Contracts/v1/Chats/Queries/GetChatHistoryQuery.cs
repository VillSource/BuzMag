using Mediator;
using Villsource.BuzMag.CoreAi.Contracts.v1.Chats.Dtos;

namespace Villsource.BuzMag.CoreAi.Contracts.v1.Chats.Queries;

public sealed record GetChatHistoryQuery(string RefId) : IRequest<IReadOnlyList<ChatHistoryMessageDto>>;
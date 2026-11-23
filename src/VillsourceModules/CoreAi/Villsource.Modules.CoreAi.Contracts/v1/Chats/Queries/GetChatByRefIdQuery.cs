using Mediator;
using Villsource.Modules.CoreAi.Contracts.v1.Chats.Dtos;

namespace Villsource.Modules.CoreAi.Contracts.v1.Chats.Queries;

public sealed record GetChatByRefIdQuery(string RefId) : IRequest<ChatDetailDto>;
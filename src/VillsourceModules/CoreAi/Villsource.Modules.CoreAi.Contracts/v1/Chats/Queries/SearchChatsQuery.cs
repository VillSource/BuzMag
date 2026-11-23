using FSH.Framework.Shared.Persistence;
using Mediator;
using Villsource.Modules.CoreAi.Contracts.v1.Chats.Dtos;

namespace Villsource.Modules.CoreAi.Contracts.v1.Chats.Queries;

public sealed record SearchChatsQuery : IPagedQuery, IRequest<PagedResponse<ChatSummaryDto>>
{
    public int? PageNumber { get; set; }
    public int? PageSize { get; set; }
    public string? Sort { get; set; }
    public string? Keyword { get; set; }
}
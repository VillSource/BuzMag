using FSH.Framework.Persistence;
using FSH.Framework.Shared.Persistence;
using Mediator;
using Villsource.BuzMag.CoreAi.Contracts.v1.Chats.Dtos;
using Villsource.BuzMag.CoreAi.Contracts.v1.Chats.Queries;
using Villsource.BuzMag.CoreAi.Data;
using Villsource.BuzMag.CoreAi.Features.v1.Chats.Specifications;

namespace Villsource.BuzMag.CoreAi.Features.v1.Chats.Queries;

public sealed class SearchChatsQueryHandler(CoreAiDbContext dbContext)
    : IRequestHandler<SearchChatsQuery, PagedResponse<ChatSummaryDto>>
{
    public async ValueTask<PagedResponse<ChatSummaryDto>> Handle(
        SearchChatsQuery request,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(request);

        var spec = new SearchChatsSpec(request: request);
        return await dbContext.Chats
            .ApplySpecification(specification: spec)
            .ToPagedResponseAsync(pagination: request, cancellationToken: cancellationToken);
    }
}
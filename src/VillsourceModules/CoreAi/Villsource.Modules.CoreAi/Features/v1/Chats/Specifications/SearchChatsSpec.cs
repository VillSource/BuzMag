using FSH.Framework.Persistence;
using Microsoft.EntityFrameworkCore;
using System.Linq.Expressions;
using Villsource.Modules.CoreAi.Contracts.v1.Chats.Dtos;
using Villsource.Modules.CoreAi.Contracts.v1.Chats.Queries;
using Villsource.Modules.CoreAi.Domain.Chats;

namespace Villsource.Modules.CoreAi.Features.v1.Chats.Specifications;

public sealed class SearchChatsSpec : Specification<Chat, ChatSummaryDto>
{
    private static readonly IReadOnlyDictionary<string, Expression<Func<Chat, object>>> SortMappings =
        new Dictionary<string, Expression<Func<Chat, object>>>(StringComparer.OrdinalIgnoreCase)
        {
            ["name"] = e => e.Name,
            ["createdOnUtc"] = e => e.CreatedOnUtc,
            ["lastModifiedOnUtc"] = e => e.LastModifiedOnUtc ?? e.CreatedOnUtc
        };

    public SearchChatsSpec(SearchChatsQuery request)
    {
        ArgumentNullException.ThrowIfNull(request);

        if (!string.IsNullOrWhiteSpace(request.Keyword))
        {
            var keyword = request.Keyword.Trim();
            Where(e => EF.Functions.ILike(e.Name, $"%{keyword}%"));
        }

        ApplySortingOverride(
            sortExpression: request.Sort,
            applyDefaultOrdering: () => OrderByDescending(e => e.LastModifiedOnUtc ?? e.CreatedOnUtc),
            sortMappings: SortMappings);

        Select(e => new ChatSummaryDto(
            e.ReferenceId,
            e.Name,
            e.SummarizeBeforeMessageId != null,
            e.Messages.Count(m => !m.IsDeleted),
            e.CreatedOnUtc,
            e.LastModifiedOnUtc));
    }
}
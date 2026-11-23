using FSH.Framework.Persistence;
using Microsoft.EntityFrameworkCore;
using System.Linq.Expressions;
using Villsource.Modules.CoreAi.Contracts.v1.ModelConfigs;
using Villsource.Modules.CoreAi.Contracts.v1.ModelConfigs.Queries;
using Villsource.Modules.CoreAi.Domain.ModelConfigs;

namespace Villsource.Modules.CoreAi.Features.v1.ModelConfigs.Specifications;

public sealed class SearchProvidersSpec : Specification<Provider, ProviderSummaryDto>
{
    private static readonly IReadOnlyDictionary<string, Expression<Func<Provider, object>>> SortMappings =
        new Dictionary<string, Expression<Func<Provider, object>>>(StringComparer.OrdinalIgnoreCase)
        {
            ["name"]         = e => e.Name,
            ["isActive"]     = e => e.IsActive,
            ["createdOnUtc"] = e => e.CreatedOnUtc
        };

    public SearchProvidersSpec(SearchProvidersQuery request)
    {
        ArgumentNullException.ThrowIfNull(request);

        if (request.IsActive.HasValue)
        {
            Where(e => e.IsActive == request.IsActive.Value);
        }

        if (!string.IsNullOrWhiteSpace(request.Keyword))
        {
            var keyword = request.Keyword.Trim();
            Where(e =>
                EF.Functions.ILike(e.Name, $"%{keyword}%") ||
                (e.BaseUrl != null && EF.Functions.ILike(e.BaseUrl, $"%{keyword}%")));
        }

        ApplySortingOverride(
            sortExpression:       request.Sort,
            applyDefaultOrdering: () => OrderBy(e => e.Name),
            sortMappings:         SortMappings);

        Select(e => new ProviderSummaryDto(
            e.ReferenceId,
            e.Name,
            e.BaseUrl,
            e.KeyHint,
            e.IsActive,
            e.Models.Count(m => !m.IsDeleted && m.IsActive)));
    }
}
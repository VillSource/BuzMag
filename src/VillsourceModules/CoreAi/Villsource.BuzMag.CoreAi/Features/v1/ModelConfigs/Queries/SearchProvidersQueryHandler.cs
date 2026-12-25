using FSH.Framework.Persistence;
using FSH.Framework.Shared.Persistence;
using Mediator;
using Villsource.BuzMag.CoreAi.Contracts.v1.ModelConfigs;
using Villsource.BuzMag.CoreAi.Contracts.v1.ModelConfigs.Queries;
using Villsource.BuzMag.CoreAi.Data;
using Villsource.BuzMag.CoreAi.Features.v1.ModelConfigs.Specifications;

namespace Villsource.BuzMag.CoreAi.Features.v1.ModelConfigs.Queries;

public sealed class SearchProvidersQueryHandler(CoreAiDbContext dbContext)
    : IRequestHandler<SearchProvidersQuery, PagedResponse<ProviderSummaryDto>>
{
    public async ValueTask<PagedResponse<ProviderSummaryDto>> Handle(
        SearchProvidersQuery request,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(request);

        var spec = new SearchProvidersSpec(request: request);
        return await dbContext.Providers
            .ApplySpecification(specification: spec)
            .ToPagedResponseAsync(pagination: request, cancellationToken: cancellationToken);
    }
}
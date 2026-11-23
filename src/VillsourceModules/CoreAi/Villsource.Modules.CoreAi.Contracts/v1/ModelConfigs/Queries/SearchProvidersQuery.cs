using FSH.Framework.Shared.Persistence;
using Mediator;

namespace Villsource.Modules.CoreAi.Contracts.v1.ModelConfigs.Queries;

public sealed record SearchProvidersQuery : IPagedQuery, IRequest<PagedResponse<ProviderSummaryDto>>
{
    public int? PageNumber { get; set; }
    public int? PageSize { get; set; }
    public string? Sort { get; set; }
    public string? Keyword { get; set; }
    public bool? IsActive { get; set; }
}
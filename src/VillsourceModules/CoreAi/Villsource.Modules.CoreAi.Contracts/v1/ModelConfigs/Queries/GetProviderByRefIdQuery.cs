using Mediator;

namespace Villsource.Modules.CoreAi.Contracts.v1.ModelConfigs.Queries;

public sealed record GetProviderByRefIdQuery(string RefId) : IRequest<ProviderDetailDto>;
using Mediator;

namespace Villsource.BuzMag.CoreAi.Contracts.v1.ModelConfigs.Queries;

public sealed record GetProviderByRefIdQuery(string RefId) : IRequest<ProviderDetailDto>;
using FSH.Framework.Core.Exceptions;
using FSH.Framework.Persistence;
using Mediator;
using Microsoft.EntityFrameworkCore;
using Villsource.Modules.CoreAi.Contracts.v1.ModelConfigs;
using Villsource.Modules.CoreAi.Contracts.v1.ModelConfigs.Queries;
using Villsource.Modules.CoreAi.Data;
using Villsource.Modules.CoreAi.Features.v1.ModelConfigs.Specifications;

namespace Villsource.Modules.CoreAi.Features.v1.ModelConfigs.Queries;

public sealed class GetProviderByRefIdQueryHandler(CoreAiDbContext dbContext)
    : IRequestHandler<GetProviderByRefIdQuery, ProviderDetailDto>
{
    public async ValueTask<ProviderDetailDto> Handle(
        GetProviderByRefIdQuery request,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(request);

        var spec = new GetProviderByRefIdSpec(refId: request.RefId);
        var entity = await dbContext.Providers
                         .ApplySpecification(specification: spec)
                         .FirstOrDefaultAsync(cancellationToken: cancellationToken)
                     ?? throw new NotFoundException($"Provider '{request.RefId}' was not found.");

        return Mappers.ProviderMapper.ToDetailDto(entity);
    }
}
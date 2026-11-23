using FSH.Framework.Core.Exceptions;
using Mediator;
using Microsoft.EntityFrameworkCore;
using Villsource.Modules.CoreAi.Contracts.v1.ModelConfigs.Commands;
using Villsource.Modules.CoreAi.Data;

namespace Villsource.Modules.CoreAi.Features.v1.ModelConfigs.Commands;

public sealed class UpdateProviderCommandHandler(CoreAiDbContext dbContext)
    : IRequestHandler<UpdateProviderCommand, string>
{
    public async ValueTask<string> Handle(
        UpdateProviderCommand request,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(request);

        var entity = await dbContext.Providers
                         .FirstOrDefaultAsync(e => e.ReferenceId == request.RefId, cancellationToken)
                     ?? throw new NotFoundException($"Provider '{request.RefId}' was not found.");

        entity.Update(name: request.Name, baseUrl: request.BaseUrl);

        await dbContext.SaveChangesAsync(cancellationToken: cancellationToken);
        return entity.ReferenceId;
    }
}
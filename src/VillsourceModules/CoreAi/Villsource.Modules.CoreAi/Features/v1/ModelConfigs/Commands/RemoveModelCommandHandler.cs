using FSH.Framework.Core.Context;
using FSH.Framework.Core.Exceptions;
using Mediator;
using Microsoft.EntityFrameworkCore;
using Villsource.Modules.CoreAi.Contracts.v1.ModelConfigs.Commands;
using Villsource.Modules.CoreAi.Data;
using Villsource.Modules.CoreAi.Domain.ModelConfigs;

namespace Villsource.Modules.CoreAi.Features.v1.ModelConfigs.Commands;

public sealed class RemoveModelCommandHandler(
    CoreAiDbContext dbContext,
    ICurrentUser currentUser)
    : IRequestHandler<RemoveModelCommand, string>
{
    public async ValueTask<string> Handle(
        RemoveModelCommand request,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(request);

        var provider = await dbContext.Providers
                           .Include(p => Enumerable.Where<Model>(p.Models, m => !m.IsDeleted))
                           .FirstOrDefaultAsync(p => p.ReferenceId == request.ProviderRefId, cancellationToken)
                       ?? throw new NotFoundException($"Provider '{request.ProviderRefId}' was not found.");

        provider.RemoveModel(
            modelRefId: request.ModelRefId,
            deletedBy:  currentUser.GetUserId().ToString());

        await dbContext.SaveChangesAsync(cancellationToken: cancellationToken);
        return request.ModelRefId;
    }
}
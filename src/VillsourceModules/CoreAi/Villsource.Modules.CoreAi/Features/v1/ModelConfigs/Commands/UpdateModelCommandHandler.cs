using FSH.Framework.Core.Exceptions;
using Mediator;
using Microsoft.EntityFrameworkCore;
using Villsource.Modules.CoreAi.Contracts.Constaints;
using Villsource.Modules.CoreAi.Contracts.v1.ModelConfigs.Commands;
using Villsource.Modules.CoreAi.Data;
using Villsource.Modules.CoreAi.Domain.ModelConfigs;

namespace Villsource.Modules.CoreAi.Features.v1.ModelConfigs.Commands;

public sealed class UpdateModelCommandHandler(CoreAiDbContext dbContext)
    : IRequestHandler<UpdateModelCommand, string>
{
    public async ValueTask<string> Handle(
        UpdateModelCommand request,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(request);

        var provider = await dbContext.Providers
                           .Include(p => Enumerable.Where<Model>(p.Models, m => !m.IsDeleted))
                           .FirstOrDefaultAsync(p => p.ReferenceId == request.ProviderRefId, cancellationToken)
                       ?? throw new NotFoundException($"Provider '{request.ProviderRefId}' was not found.");

        var level = IntelligentLevel.Get(request.Level.Trim().ToUpperInvariant());
        var model = provider.UpdateModel(
            modelRefId: request.ModelRefId,
            name:       request.Name,
            level:      level,
            isActive:   request.IsActive);

        await dbContext.SaveChangesAsync(cancellationToken: cancellationToken);
        return model.ReferenceId;
    }
}
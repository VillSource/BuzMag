using FSH.Framework.Core.Context;
using FSH.Framework.Core.Exceptions;
using Mediator;
using Microsoft.EntityFrameworkCore;
using Villsource.BuzMag.CoreAi.Contracts.v1.ModelConfigs.Commands;
using Villsource.BuzMag.CoreAi.Data;
using Villsource.BuzMag.CoreAi.Domain.ModelConfigs;

namespace Villsource.BuzMag.CoreAi.Features.v1.ModelConfigs.Commands;

public sealed class DeleteProviderCommandHandler(
    CoreAiDbContext dbContext,
    ICurrentUser currentUser)
    : IRequestHandler<DeleteProviderCommand, string>
{
    public async ValueTask<string> Handle(
        DeleteProviderCommand request,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(request);

        var entity = await dbContext.Providers
                         .Include(e => Enumerable.Where<Model>(e.Models, m => !m.IsDeleted))
                         .FirstOrDefaultAsync(e => e.ReferenceId == request.RefId, cancellationToken)
                     ?? throw new NotFoundException($"Provider '{request.RefId}' was not found.");

        entity.Delete(deletedBy: currentUser.GetUserId().ToString());

        await dbContext.SaveChangesAsync(cancellationToken: cancellationToken);
        return entity.ReferenceId;
    }
}
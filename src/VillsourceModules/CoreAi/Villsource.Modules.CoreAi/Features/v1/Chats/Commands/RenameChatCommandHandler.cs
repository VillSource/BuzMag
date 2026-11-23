using FSH.Framework.Core.Exceptions;
using Mediator;
using Microsoft.EntityFrameworkCore;
using Villsource.Modules.CoreAi.Contracts.v1.Chats.Commands;
using Villsource.Modules.CoreAi.Data;

namespace Villsource.Modules.CoreAi.Features.v1.Chats.Commands;

public sealed class RenameChatCommandHandler(CoreAiDbContext dbContext)
    : IRequestHandler<RenameChatCommand, string>
{
    public async ValueTask<string> Handle(
        RenameChatCommand request,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(request);

        var entity = await dbContext.Chats
                         .FirstOrDefaultAsync(c => c.ReferenceId == request.RefId, cancellationToken)
                     ?? throw new NotFoundException($"Chat '{request.RefId}' was not found.");

        entity.Rename(name: request.Name);

        await dbContext.SaveChangesAsync(cancellationToken: cancellationToken);
        return entity.ReferenceId;
    }
}
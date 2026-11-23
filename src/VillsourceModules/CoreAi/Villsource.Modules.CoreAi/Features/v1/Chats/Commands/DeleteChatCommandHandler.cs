using FSH.Framework.Core.Context;
using FSH.Framework.Core.Exceptions;
using Mediator;
using Microsoft.EntityFrameworkCore;
using Villsource.Modules.CoreAi.Contracts.v1.Chats.Commands;
using Villsource.Modules.CoreAi.Data;
using Villsource.Modules.CoreAi.Domain.Chats;

namespace Villsource.Modules.CoreAi.Features.v1.Chats.Commands;

public sealed class DeleteChatCommandHandler(
    CoreAiDbContext dbContext,
    ICurrentUser currentUser)
    : IRequestHandler<DeleteChatCommand, string>
{
    public async ValueTask<string> Handle(
        DeleteChatCommand request,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(request);

        var chat = await dbContext.Chats
                       .Include(c => Enumerable.Where<Message>(c.Messages, m => !m.IsDeleted))
                       .FirstOrDefaultAsync(c => c.ReferenceId == request.RefId, cancellationToken)
                   ?? throw new NotFoundException($"Chat '{request.RefId}' was not found.");

        chat.Delete(deletedBy: currentUser.GetUserId().ToString());

        await dbContext.SaveChangesAsync(cancellationToken: cancellationToken);
        return chat.ReferenceId;
    }
}
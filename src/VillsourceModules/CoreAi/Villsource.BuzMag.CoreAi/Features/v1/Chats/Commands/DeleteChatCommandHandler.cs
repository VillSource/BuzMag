using FSH.Framework.Core.Context;
using FSH.Framework.Core.Exceptions;
using Mediator;
using Microsoft.EntityFrameworkCore;
using Villsource.BuzMag.CoreAi.Contracts.v1.Chats.Commands;
using Villsource.BuzMag.CoreAi.Data;
using Villsource.BuzMag.CoreAi.Domain.Chats;

namespace Villsource.BuzMag.CoreAi.Features.v1.Chats.Commands;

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
using FSH.Framework.Core.Exceptions;
using Mediator;
using Microsoft.EntityFrameworkCore;
using Villsource.Modules.CoreAi.Contracts.Constaints;
using Villsource.Modules.CoreAi.Contracts.v1.Chats.Commands;
using Villsource.Modules.CoreAi.Data;
using Villsource.Modules.CoreAi.Domain.Chats;

namespace Villsource.Modules.CoreAi.Features.v1.Chats.Commands;

public sealed class AddChatMessageCommandHandler(CoreAiDbContext dbContext)
    : IRequestHandler<AddChatMessageCommand, string>
{
    public async ValueTask<string> Handle(
        AddChatMessageCommand request,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(request);

        var type = MessageType.Get(request.Type.Trim().ToUpperInvariant());

        var chatQuery = dbContext.Chats.AsQueryable();
        if (type == MessageType.System)
        {
            chatQuery = chatQuery.Include(c => Enumerable.Where<Message>(c.Messages, m => !m.IsDeleted && m.Type == MessageType.System));
        }

        var chat = await chatQuery
                       .FirstOrDefaultAsync(c => c.ReferenceId == request.ChatRefId, cancellationToken)
                   ?? throw new NotFoundException($"Chat '{request.ChatRefId}' was not found.");

        var hadSystemPrompt = type == MessageType.System
                              && chat.Messages.Any(m => !m.IsDeleted && m.Type == MessageType.System);

        var message = chat.AddMessage(type: type, content: request.Content);
        if (!hadSystemPrompt)
        {
            await dbContext.Messages.AddAsync(entity: message, cancellationToken: cancellationToken);
        }

        await dbContext.SaveChangesAsync(cancellationToken: cancellationToken);
        return message.ReferenceId;
    }
}
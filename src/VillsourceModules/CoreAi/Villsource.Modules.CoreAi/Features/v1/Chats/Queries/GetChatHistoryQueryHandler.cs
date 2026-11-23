using FSH.Framework.Core.Exceptions;
using Mediator;
using Microsoft.EntityFrameworkCore;
using Villsource.Modules.CoreAi.Contracts.Constaints;
using Villsource.Modules.CoreAi.Contracts.v1.Chats.Dtos;
using Villsource.Modules.CoreAi.Contracts.v1.Chats.Queries;
using Villsource.Modules.CoreAi.Data;
using Villsource.Modules.CoreAi.Domain.Chats;

namespace Villsource.Modules.CoreAi.Features.v1.Chats.Queries;

public sealed class GetChatHistoryQueryHandler(CoreAiDbContext dbContext)
    : IRequestHandler<GetChatHistoryQuery, IReadOnlyList<ChatHistoryMessageDto>>
{
    public async ValueTask<IReadOnlyList<ChatHistoryMessageDto>> Handle(
        GetChatHistoryQuery request,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(request);

        var chat = await dbContext.Chats
                       .AsNoTracking()
                       .Where(c => c.ReferenceId == request.RefId)
                       .Select(c => new { c.Id, c.SummarizeBeforeMessageId, c.SummarizeContent })
                       .FirstOrDefaultAsync(cancellationToken: cancellationToken)
                   ?? throw new NotFoundException($"Chat '{request.RefId}' was not found.");

        var query = dbContext.Messages
            .AsNoTracking()
            .Where(m => m.ChatId == chat.Id && !m.IsDeleted);

        if (chat.SummarizeBeforeMessageId is { } cutoffId)
        {
            query = query.Where(m => m.Type == MessageType.System || m.Id >= cutoffId);
        }

        var windowMessages = await query
            .OrderBy(m => m.Id)
            .Select(m => new ChatMessageView(m.Type, m.Content))
            .ToListAsync(cancellationToken: cancellationToken);

        var composed = Chat.ComposeHistory(
            orderedWindowMessages: windowMessages,
            summarizeContent: chat.SummarizeContent);

        return [.. composed.Select(m => Mappers.ChatMapper.ToDto(m))];
    }
}
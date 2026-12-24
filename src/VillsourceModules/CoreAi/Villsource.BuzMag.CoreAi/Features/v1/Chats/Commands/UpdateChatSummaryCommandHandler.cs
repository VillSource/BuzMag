using FSH.Framework.Core.Exceptions;
using Mediator;
using Microsoft.EntityFrameworkCore;
using Villsource.BuzMag.CoreAi.Contracts.v1.Chats.Commands;
using Villsource.BuzMag.CoreAi.Data;

namespace Villsource.BuzMag.CoreAi.Features.v1.Chats.Commands;

public sealed class UpdateChatSummaryCommandHandler(CoreAiDbContext dbContext)
    : IRequestHandler<UpdateChatSummaryCommand, string>
{
    public async ValueTask<string> Handle(
        UpdateChatSummaryCommand request,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(request);

        var chat = await dbContext.Chats
                       .FirstOrDefaultAsync(c => c.ReferenceId == request.ChatRefId, cancellationToken)
                   ?? throw new NotFoundException($"Chat '{request.ChatRefId}' was not found.");

        var targetMessageId = await dbContext.Messages
                                  .AsNoTracking()
                                  .Where(m => m.ChatId == chat.Id
                                              && !m.IsDeleted
                                              && m.ReferenceId == request.SummarizeBeforeMessageRefId)
                                  .Select(m => (Guid?)m.Id)
                                  .FirstOrDefaultAsync(cancellationToken: cancellationToken)
                              ?? throw new NotFoundException(
                                  $"Message '{request.SummarizeBeforeMessageRefId}' was not found in chat '{request.ChatRefId}'.");

        chat.UpdateSummary(
            summarizeBeforeMessageId: targetMessageId,
            summarizeContent: request.SummarizeContent);

        await dbContext.SaveChangesAsync(cancellationToken: cancellationToken);
        return chat.ReferenceId;
    }
}
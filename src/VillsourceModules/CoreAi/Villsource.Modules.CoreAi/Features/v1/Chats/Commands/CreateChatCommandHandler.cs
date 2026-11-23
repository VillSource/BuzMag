using Mediator;
using Villsource.Modules.CoreAi.Contracts.v1.Chats.Commands;
using Villsource.Modules.CoreAi.Data;
using Villsource.Modules.CoreAi.Domain.Chats;

namespace Villsource.Modules.CoreAi.Features.v1.Chats.Commands;

public sealed class CreateChatCommandHandler(CoreAiDbContext dbContext)
    : IRequestHandler<CreateChatCommand, string>
{
    public async ValueTask<string> Handle(
        CreateChatCommand request,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(request);

        var entity = Chat.Create(
            name: request.Name,
            systemPrompt: request.SystemPrompt);

        await dbContext.Chats.AddAsync(entity: entity, cancellationToken: cancellationToken);
        await dbContext.SaveChangesAsync(cancellationToken: cancellationToken);

        return entity.ReferenceId;
    }
}
using FSH.Framework.Core.Exceptions;
using FSH.Framework.Persistence;
using Mediator;
using Microsoft.EntityFrameworkCore;
using Villsource.Modules.CoreAi.Contracts.v1.Chats.Dtos;
using Villsource.Modules.CoreAi.Contracts.v1.Chats.Queries;
using Villsource.Modules.CoreAi.Data;
using Villsource.Modules.CoreAi.Features.v1.Chats.Specifications;

namespace Villsource.Modules.CoreAi.Features.v1.Chats.Queries;

public sealed class GetChatByRefIdQueryHandler(CoreAiDbContext dbContext)
    : IRequestHandler<GetChatByRefIdQuery, ChatDetailDto>
{
    public async ValueTask<ChatDetailDto> Handle(
        GetChatByRefIdQuery request,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(request);

        var spec = new GetChatByRefIdSpec(refId: request.RefId);
        var entity = await dbContext.Chats
                         .ApplySpecification(specification: spec)
                         .FirstOrDefaultAsync(cancellationToken: cancellationToken)
                     ?? throw new NotFoundException($"Chat '{request.RefId}' was not found.");

        return Mappers.ChatMapper.ToDetailDto(entity);
    }
}
using FSH.Framework.Persistence.Specifications;
using Villsource.BuzMag.CoreAi.Domain.Chats;

namespace Villsource.BuzMag.CoreAi.Features.v1.Chats.Specifications;

public sealed class GetChatByRefIdSpec : Specification<Chat>
{
    public GetChatByRefIdSpec(string refId)
    {
        Where(e => e.ReferenceId == refId);
        Include(e => e.Messages.Where(m => !m.IsDeleted));
    }
}
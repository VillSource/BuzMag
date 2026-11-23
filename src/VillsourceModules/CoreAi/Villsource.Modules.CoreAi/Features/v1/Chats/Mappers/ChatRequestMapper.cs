using Riok.Mapperly.Abstractions;
using Villsource.Modules.CoreAi.Contracts.v1.Chats.Commands;
using Villsource.Modules.CoreAi.Features.v1.Chats.Endpoints;

namespace Villsource.Modules.CoreAi.Features.v1.Chats.Mappers;

[Mapper(RequiredMappingStrategy = RequiredMappingStrategy.Target)]
internal static partial class ChatRequestMapper
{
    internal static partial RenameChatCommand ToCommand(
        this RenameChatRequest request,
        string refId);

    internal static partial AddChatMessageCommand ToCommand(
        this AddChatMessageRequest request,
        string chatRefId);

    internal static partial UpdateChatSummaryCommand ToCommand(
        this UpdateChatSummaryRequest request,
        string chatRefId);
}
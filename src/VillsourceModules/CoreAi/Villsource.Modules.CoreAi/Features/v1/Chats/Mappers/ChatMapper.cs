using Riok.Mapperly.Abstractions;
using System.Diagnostics.CodeAnalysis;
using Villsource.Modules.CoreAi.Contracts.Constaints;
using Villsource.Modules.CoreAi.Contracts.v1.Chats.Commands;
using Villsource.Modules.CoreAi.Contracts.v1.Chats.Dtos;
using Villsource.Modules.CoreAi.Domain.Chats;
using Villsource.Modules.CoreAi.Features.v1.Chats.Endpoints;

namespace Villsource.Modules.CoreAi.Features.v1.Chats.Mappers;

[Mapper(RequiredMappingStrategy = RequiredMappingStrategy.Target)]
public static partial class ChatMapper
{
    [MapProperty(nameof(Chat.ReferenceId), nameof(ChatDetailDto.RefId))]
    [MapPropertyFromSource(nameof(ChatDetailDto.Messages), Use = nameof(MapMessages))]
    [MapPropertyFromSource(nameof(ChatDetailDto.CreatedOnUtc), Use = nameof(GetCreatedOnUtc))]
    [MapPropertyFromSource(nameof(ChatDetailDto.LastModifiedOnUtc), Use = nameof(GetLastModifiedOnUtc))]
    public static partial ChatDetailDto ToDetailDto(this Chat entity);


    internal static partial StreamChatPromptCommand ToCommand(
        this StreamChatPromptRequest request,
        string chatRefId);
    public static partial ChatHistoryMessageDto ToDto(this ChatMessageView view);
    
    [MapProperty(nameof(Message.ReferenceId), nameof(MessageDto.RefId))]
    [MapPropertyFromSource(nameof(MessageDto.CreatedOnUtc), Use = nameof(GetMessageCreatedOnUtc))]
    public static partial MessageDto ToDto(this Message message, string chatRefId);

    private static string MapMessageType(MessageType type) => type.Key;

    private static DateTimeOffset GetCreatedOnUtc(Chat entity) => entity.CreatedOnUtc;

    private static DateTimeOffset? GetLastModifiedOnUtc(Chat entity) => entity.LastModifiedOnUtc;

    private static DateTimeOffset GetMessageCreatedOnUtc(Message entity) => entity.CreatedOnUtc;

    [SuppressMessage("Performance", "CA1859:Use concrete types when possible for improved performance")]
    private static IReadOnlyList<MessageDto> MapMessages(Chat entity) =>
        entity.Messages
            .Where(m => !m.IsDeleted)
            .OrderBy(m => m.Id)
            .Select(m => m.ToDto(entity.ReferenceId))
            .ToList();
}
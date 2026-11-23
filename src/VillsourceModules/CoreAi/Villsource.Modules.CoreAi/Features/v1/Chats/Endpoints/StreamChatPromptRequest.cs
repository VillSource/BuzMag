namespace Villsource.Modules.CoreAi.Features.v1.Chats.Endpoints;

internal sealed record StreamChatPromptRequest(
    string Prompt,
    string? ModelRefId = null,
    string? Level = null,
    double? Temperature = null);
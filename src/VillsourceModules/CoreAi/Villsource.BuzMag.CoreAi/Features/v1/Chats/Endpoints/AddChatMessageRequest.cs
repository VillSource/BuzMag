namespace Villsource.BuzMag.CoreAi.Features.v1.Chats.Endpoints;

internal sealed record AddChatMessageRequest(
    string Type,
    string Content);
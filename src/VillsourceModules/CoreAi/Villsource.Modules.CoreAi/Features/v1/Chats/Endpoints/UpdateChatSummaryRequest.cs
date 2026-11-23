namespace Villsource.Modules.CoreAi.Features.v1.Chats.Endpoints;

internal sealed record UpdateChatSummaryRequest(
    string SummarizeBeforeMessageRefId,
    string SummarizeContent);
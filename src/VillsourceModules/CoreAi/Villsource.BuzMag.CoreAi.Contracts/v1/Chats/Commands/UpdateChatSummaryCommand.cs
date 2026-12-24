using Mediator;

namespace Villsource.BuzMag.CoreAi.Contracts.v1.Chats.Commands;

public sealed record UpdateChatSummaryCommand(
    string ChatRefId,
    string SummarizeBeforeMessageRefId,
    string SummarizeContent) : IRequest<string>;
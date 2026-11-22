using Mediator;

namespace Villsource.Modules.CoreAi.Contracts.v1.Chats.Commands;

public sealed record UpdateChatSummaryCommand(
    string ChatRefId,
    string SummarizeBeforeMessageRefId,
    string SummarizeContent) : IRequest<string>;
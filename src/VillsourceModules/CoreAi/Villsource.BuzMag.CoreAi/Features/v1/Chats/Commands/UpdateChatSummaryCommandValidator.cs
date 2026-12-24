using FluentValidation;
using Villsource.BuzMag.CoreAi.Contracts.v1.Chats.Commands;
using Villsource.Tool.UniqueKey;

namespace Villsource.BuzMag.CoreAi.Features.v1.Chats.Commands;

public sealed class UpdateChatSummaryCommandValidator : AbstractValidator<UpdateChatSummaryCommand>
{
    public UpdateChatSummaryCommandValidator()
    {
        RuleFor(x => x.ChatRefId).NotEmpty().MaximumLength(VillsourceId.KeySizes);
        RuleFor(x => x.SummarizeBeforeMessageRefId).NotEmpty().MaximumLength(VillsourceId.KeySizes);
        RuleFor(x => x.SummarizeContent).NotEmpty();
    }
}
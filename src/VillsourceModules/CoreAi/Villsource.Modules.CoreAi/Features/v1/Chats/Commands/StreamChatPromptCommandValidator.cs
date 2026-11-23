using FluentValidation;
using Villsource.Modules.CoreAi.Contracts.Constaints;
using Villsource.Modules.CoreAi.Contracts.v1.Chats.Commands;
using Villsource.Tool.UniqueKey;

namespace Villsource.Modules.CoreAi.Features.v1.Chats.Commands;

public sealed class StreamChatPromptCommandValidator : AbstractValidator<StreamChatPromptCommand>
{
    public StreamChatPromptCommandValidator()
    {
        RuleFor(x => x.ChatRefId).NotEmpty().MaximumLength(VillsourceId.KeySizes);
        RuleFor(x => x.Prompt).NotEmpty();
        RuleFor(x => x.ModelRefId)
            .MaximumLength(VillsourceId.KeySizes)
            .When(x => !string.IsNullOrWhiteSpace(x.ModelRefId));
        RuleFor(x => x.Level)
            .Must(level => IntelligentLevel.TryGet(level!.Trim().ToUpperInvariant(), out _))
            .WithMessage("Level must be one of: NORMAL, ANALYSIS, SPECIALIST.")
            .When(x => !string.IsNullOrWhiteSpace(x.Level));
        RuleFor(x => x.Temperature)
            .InclusiveBetween(0.0, 2.0)
            .When(x => x.Temperature.HasValue);
    }
}
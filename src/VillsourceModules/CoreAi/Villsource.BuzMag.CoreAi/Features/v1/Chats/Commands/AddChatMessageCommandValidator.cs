using FluentValidation;
using Villsource.BuzMag.CoreAi.Contracts.Constaints;
using Villsource.BuzMag.CoreAi.Contracts.v1.Chats.Commands;
using Villsource.Tool.UniqueKey;

namespace Villsource.BuzMag.CoreAi.Features.v1.Chats.Commands;

public sealed class AddChatMessageCommandValidator : AbstractValidator<AddChatMessageCommand>
{
    public AddChatMessageCommandValidator()
    {
        RuleFor(x => x.ChatRefId).NotEmpty().MaximumLength(VillsourceId.KeySizes);
        RuleFor(x => x.Type)
            .NotEmpty()
            .Must(type => MessageType.TryGet(type.Trim().ToUpperInvariant(), out _))
            .WithMessage("Type must be one of: SYS, USR, AI.");
        RuleFor(x => x.Content).NotEmpty();
    }
}
using FluentValidation;
using Villsource.Modules.CoreAi.Contracts.v1.Chats.Commands;
using Villsource.Tool.UniqueKey;

namespace Villsource.Modules.CoreAi.Features.v1.Chats.Commands;

public sealed class RenameChatCommandValidator : AbstractValidator<RenameChatCommand>
{
    public RenameChatCommandValidator()
    {
        RuleFor(x => x.RefId).NotEmpty().MaximumLength(VillsourceId.KeySizes);
        RuleFor(x => x.Name).NotEmpty().MaximumLength(250);
    }
}
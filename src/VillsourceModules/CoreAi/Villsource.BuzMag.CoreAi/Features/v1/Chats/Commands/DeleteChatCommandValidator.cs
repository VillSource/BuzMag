using FluentValidation;
using Villsource.BuzMag.CoreAi.Contracts.v1.Chats.Commands;
using Villsource.Tool.UniqueKey;

namespace Villsource.BuzMag.CoreAi.Features.v1.Chats.Commands;

public sealed class DeleteChatCommandValidator : AbstractValidator<DeleteChatCommand>
{
    public DeleteChatCommandValidator()
    {
        RuleFor(x => x.RefId).NotEmpty().MaximumLength(VillsourceId.KeySizes);
    }
}
using FluentValidation;
using Villsource.BuzMag.CoreAi.Contracts.v1.Chats.Commands;

namespace Villsource.BuzMag.CoreAi.Features.v1.Chats.Commands;

public sealed class CreateChatCommandValidator : AbstractValidator<CreateChatCommand>
{
    public CreateChatCommandValidator()
    {
        RuleFor(x => x.Name).NotEmpty().MaximumLength(250);
    }
}
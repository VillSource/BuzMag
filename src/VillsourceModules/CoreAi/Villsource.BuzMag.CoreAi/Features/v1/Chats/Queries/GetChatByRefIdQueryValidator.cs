using FluentValidation;
using Villsource.BuzMag.CoreAi.Contracts.v1.Chats.Queries;
using Villsource.Tool.UniqueKey;

namespace Villsource.BuzMag.CoreAi.Features.v1.Chats.Queries;

public sealed class GetChatByRefIdQueryValidator : AbstractValidator<GetChatByRefIdQuery>
{
    public GetChatByRefIdQueryValidator()
    {
        RuleFor(x => x.RefId).NotEmpty().MaximumLength(VillsourceId.KeySizes);
    }
}
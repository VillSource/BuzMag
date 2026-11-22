using FluentValidation;
using Villsource.Modules.CoreAi.Contracts.v1.Chats.Queries;

namespace Villsource.Modules.CoreAi.Features.v1.Chats.Queries;

public sealed class SearchChatsQueryValidator : AbstractValidator<SearchChatsQuery>
{
    public SearchChatsQueryValidator()
    {
        RuleFor(x => x.PageNumber).GreaterThanOrEqualTo(1).When(x => x.PageNumber.HasValue);
        RuleFor(x => x.PageSize).InclusiveBetween(1, 100).When(x => x.PageSize.HasValue);
    }
}
using FluentValidation;
using Villsource.FSH.Modules.People.Contracts.Constants;
using Villsource.FSH.Modules.People.Contracts.v1.Transactions;

namespace Villsource.FSH.Modules.People.Features.v1.Transactions.Queries;

public sealed class SearchWorkforceTransactionsQueryValidator : AbstractValidator<SearchWorkforceTransactionsQuery>
{
    public SearchWorkforceTransactionsQueryValidator()
    {
        RuleFor(x => x.PageNumber).GreaterThanOrEqualTo(1).When(x => x.PageNumber.HasValue);
        RuleFor(x => x.PageSize).InclusiveBetween(1, 200).When(x => x.PageSize.HasValue);
        RuleFor(x => x.ActionType)
            .Must(WorkforceActionType.IsValidKey)
            .When(x => !string.IsNullOrWhiteSpace(x.ActionType));
        RuleFor(x => x.LifecycleState)
            .Must(TransactionLifecycleState.IsValidKey)
            .When(x => !string.IsNullOrWhiteSpace(x.LifecycleState));
    }
}

using FluentValidation;
using Villsource.FSH.Modules.People.Contracts.v1.Transactions;
using Villsource.Tool.UniqueKey;

namespace Villsource.FSH.Modules.People.Features.v1.Transactions.Commands;

public sealed class CancelScheduledTransactionCommandValidator : AbstractValidator<CancelScheduledTransactionCommand>
{
    public CancelScheduledTransactionCommandValidator()
    {
        RuleFor(x => x.TransactionRefId).NotEmpty().MaximumLength(VillsourceId.KeySizes);
    }
}

using FluentValidation;
using Villsource.BuzMag.People.Contracts.v1.Transactions;
using Villsource.Tool.UniqueKey;

namespace Villsource.BuzMag.People.Features.v1.Transactions.Commands;

public sealed class CancelScheduledTransactionCommandValidator : AbstractValidator<CancelScheduledTransactionCommand>
{
    public CancelScheduledTransactionCommandValidator()
    {
        RuleFor(x => x.TransactionRefId).NotEmpty().MaximumLength(VillsourceId.KeySizes);
    }
}

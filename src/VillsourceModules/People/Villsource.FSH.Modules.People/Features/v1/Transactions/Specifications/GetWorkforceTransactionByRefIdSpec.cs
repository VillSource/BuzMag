using FSH.Framework.Persistence.Specifications;
using Villsource.FSH.Modules.People.Domain.Transactions;

namespace Villsource.FSH.Modules.People.Features.v1.Transactions.Specifications;

internal sealed class GetWorkforceTransactionByRefIdSpec : Specification<WorkforceTransaction>
{
    public GetWorkforceTransactionByRefIdSpec(string transactionRefId)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(transactionRefId);
        var trimmed = transactionRefId.Trim();
        Where(t => t.ReferenceId == trimmed);
    }
}

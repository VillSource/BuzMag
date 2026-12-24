using FSH.Framework.Persistence;
using FSH.Framework.Shared.Persistence;
using Mediator;
using Microsoft.EntityFrameworkCore;
using Villsource.FSH.Modules.People.Contracts.v1.Transactions;
using Villsource.FSH.Modules.People.Data;
using Villsource.FSH.Modules.People.Features.v1.Transactions.Specifications;

namespace Villsource.FSH.Modules.People.Features.v1.Transactions.Queries;

public sealed class SearchWorkforceTransactionsQueryHandler(PeopleDbContext dbContext)
    : IRequestHandler<SearchWorkforceTransactionsQuery, PagedResponse<WorkforceTransactionSummaryDto>>
{
    public async ValueTask<PagedResponse<WorkforceTransactionSummaryDto>> Handle(
        SearchWorkforceTransactionsQuery request,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(request);

        bool useILike = dbContext.Database.IsNpgsql();
        return await dbContext.WorkforceTransactions
            .ApplySpecification(new SearchWorkforceTransactionsSpec(request, useILike))
            .ToPagedResponseAsync(request, cancellationToken)
            .ConfigureAwait(false);
    }
}

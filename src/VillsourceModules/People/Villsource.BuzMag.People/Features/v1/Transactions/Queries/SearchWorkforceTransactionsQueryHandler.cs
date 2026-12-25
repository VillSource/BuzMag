using FSH.Framework.Persistence;
using FSH.Framework.Shared.Persistence;
using Mediator;
using Microsoft.EntityFrameworkCore;
using Villsource.BuzMag.People.Contracts.v1.Transactions;
using Villsource.BuzMag.People.Data;
using Villsource.BuzMag.People.Features.v1.Transactions.Specifications;

namespace Villsource.BuzMag.People.Features.v1.Transactions.Queries;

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

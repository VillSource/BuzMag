using FSH.Framework.Core.Exceptions;
using FSH.Framework.Persistence;
using Mediator;
using Microsoft.EntityFrameworkCore;
using Villsource.FSH.Modules.People.Contracts.v1.Transactions;
using Villsource.FSH.Modules.People.Data;
using Villsource.FSH.Modules.People.Features.v1.Transactions.Mappers;
using Villsource.FSH.Modules.People.Features.v1.Transactions.Specifications;

namespace Villsource.FSH.Modules.People.Features.v1.Transactions.Queries;

public sealed class GetWorkforceTransactionByRefIdQueryHandler(PeopleDbContext dbContext)
    : IRequestHandler<GetWorkforceTransactionByRefIdQuery, WorkforceTransactionDetailDto>
{
    public async ValueTask<WorkforceTransactionDetailDto> Handle(
        GetWorkforceTransactionByRefIdQuery request,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(request);

        var tx = await dbContext.WorkforceTransactions
            .ApplySpecification(new GetWorkforceTransactionByRefIdSpec(request.TransactionRefId))
            .FirstOrDefaultAsync(cancellationToken)
            .ConfigureAwait(false)
            ?? throw new NotFoundException($"Workforce transaction '{request.TransactionRefId}' was not found.");

        return tx.ToDetailDto();
    }
}

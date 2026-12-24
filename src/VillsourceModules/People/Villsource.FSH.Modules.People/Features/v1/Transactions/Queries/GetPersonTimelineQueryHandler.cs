using FSH.Framework.Core.Exceptions;
using FSH.Framework.Persistence;
using Mediator;
using Microsoft.EntityFrameworkCore;
using Villsource.FSH.Modules.People.Contracts.v1.Transactions;
using Villsource.FSH.Modules.People.Data;
using Villsource.FSH.Modules.People.Features.v1.Transactions.Specifications;

namespace Villsource.FSH.Modules.People.Features.v1.Transactions.Queries;

public sealed class GetPersonTimelineQueryHandler(PeopleDbContext dbContext)
    : IRequestHandler<GetPersonTimelineQuery, IReadOnlyList<WorkforceTransactionSummaryDto>>
{
    public async ValueTask<IReadOnlyList<WorkforceTransactionSummaryDto>> Handle(
        GetPersonTimelineQuery request,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(request);

        var pRef = request.PersonRefId.Trim();
        Guid? personId = await dbContext.Persons
            .AsNoTracking()
            .Where(p => p.ReferenceId == pRef)
            .Select(p => (Guid?)p.Id)
            .FirstOrDefaultAsync(cancellationToken)
            .ConfigureAwait(false);

        if (!personId.HasValue)
        {
            throw new NotFoundException($"Person '{request.PersonRefId}' was not found.");
        }

        return await dbContext.WorkforceTransactions
            .ApplySpecification(new GetPersonTimelineSpec(personId.Value, request.WorkRelationshipRefId))
            .ToListAsync(cancellationToken)
            .ConfigureAwait(false);
    }
}

using FSH.Framework.Persistence;
using FSH.Framework.Shared.Persistence;
using Mediator;
using Microsoft.EntityFrameworkCore;
using Villsource.FSH.Modules.People.Contracts.v1.WorkRelationships;
using Villsource.FSH.Modules.People.Data;
using Villsource.FSH.Modules.People.Features.v1.WorkRelationships.Specifications;

namespace Villsource.FSH.Modules.People.Features.v1.WorkRelationships.Queries;

public sealed class SearchWorkRelationshipsQueryHandler(PeopleDbContext dbContext)
    : IRequestHandler<SearchWorkRelationshipsQuery, PagedResponse<WorkRelationshipSummaryDto>>
{
    public async ValueTask<PagedResponse<WorkRelationshipSummaryDto>> Handle(
        SearchWorkRelationshipsQuery request,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(request);

        bool useILike = dbContext.Database.IsNpgsql();
        return await dbContext.WorkRelationships
            .ApplySpecification(new SearchWorkRelationshipsSpec(request, useILike))
            .ToPagedResponseAsync(request, cancellationToken)
            .ConfigureAwait(false);
    }
}

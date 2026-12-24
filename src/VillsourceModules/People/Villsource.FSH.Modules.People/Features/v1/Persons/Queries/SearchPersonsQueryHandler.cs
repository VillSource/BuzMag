using FSH.Framework.Persistence;
using FSH.Framework.Shared.Persistence;
using Mediator;
using Microsoft.EntityFrameworkCore;
using Villsource.FSH.Modules.People.Contracts.v1.Persons;
using Villsource.FSH.Modules.People.Data;
using Villsource.FSH.Modules.People.Features.v1.Persons.Specifications;

namespace Villsource.FSH.Modules.People.Features.v1.Persons.Queries;

public sealed class SearchPersonsQueryHandler(PeopleDbContext dbContext)
    : IRequestHandler<SearchPersonsQuery, PagedResponse<PersonSummaryDto>>
{
    public async ValueTask<PagedResponse<PersonSummaryDto>> Handle(
        SearchPersonsQuery request,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(request);

        Guid[]? allowedPersonIds = null;
        if (!string.IsNullOrWhiteSpace(request.LegalEntityRefId))
        {
            string leRef = request.LegalEntityRefId.Trim();
            allowedPersonIds = await dbContext.WorkRelationships
                .AsNoTracking()
                .Where(w => w.LegalEntityRefId == leRef)
                .Select(w => w.PersonId)
                .Distinct()
                .ToArrayAsync(cancellationToken)
                .ConfigureAwait(false);

            if (allowedPersonIds.Length == 0)
            {
                int pageNumber = request.PageNumber is null or <= 0 ? 1 : request.PageNumber.Value;
                int pageSize = request.PageSize is null or <= 0 ? 20 : Math.Min(request.PageSize.Value, 200);

                return new PagedResponse<PersonSummaryDto>
                {
                    Items = Array.Empty<PersonSummaryDto>(),
                    PageNumber = pageNumber,
                    PageSize = pageSize,
                    TotalCount = 0,
                    TotalPages = 0
                };
            }
        }

        bool useILike = dbContext.Database.IsNpgsql();
        var spec = new SearchPersonsSpec(request, allowedPersonIds, useILike);

        var pagedRows = await dbContext.Persons
            .ApplySpecification(spec)
            .ToPagedResponseAsync(request, cancellationToken)
            .ConfigureAwait(false);

        if (pagedRows.Items.Count == 0)
        {
            return new PagedResponse<PersonSummaryDto>
            {
                Items = Array.Empty<PersonSummaryDto>(),
                PageNumber = pagedRows.PageNumber,
                PageSize = pagedRows.PageSize,
                TotalCount = pagedRows.TotalCount,
                TotalPages = pagedRows.TotalPages
            };
        }

        var pagePersonIds = pagedRows.Items.Select(r => r.PersonId).Distinct().ToArray();
        var activeCounts = await dbContext.WorkRelationships
            .AsNoTracking()
            .Where(w => pagePersonIds.Contains(w.PersonId) && w.IsActive)
            .GroupBy(w => w.PersonId)
            .Select(g => new { PersonId = g.Key, Count = g.Count() })
            .ToDictionaryAsync(x => x.PersonId, x => x.Count, cancellationToken)
            .ConfigureAwait(false);

        var items = pagedRows.Items
            .Select(r => activeCounts.TryGetValue(r.PersonId, out int count)
                ? r.Dto with { ActiveRelationshipCount = count }
                : r.Dto)
            .ToList();

        return new PagedResponse<PersonSummaryDto>
        {
            Items = items,
            PageNumber = pagedRows.PageNumber,
            PageSize = pagedRows.PageSize,
            TotalCount = pagedRows.TotalCount,
            TotalPages = pagedRows.TotalPages
        };
    }
}

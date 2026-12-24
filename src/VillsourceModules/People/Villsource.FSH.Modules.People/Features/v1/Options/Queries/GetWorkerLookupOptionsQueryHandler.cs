using FluentValidation;
using FSH.Framework.Persistence;
using FSH.Framework.Shared.Persistence;
using Mediator;
using Microsoft.EntityFrameworkCore;
using Villsource.FSH.Modules.People.Contracts.v1.Options;
using Villsource.FSH.Modules.People.Data;
using Villsource.FSH.Modules.People.Features.v1.Options.Mappers;
using Villsource.FSH.Modules.People.Features.v1.Options.Specifications;
using Villsource.ObjectValue;

namespace Villsource.FSH.Modules.People.Features.v1.Options.Queries;

public sealed class GetWorkerLookupOptionsQueryValidator : AbstractValidator<GetWorkerLookupOptionsQuery>
{
    public GetWorkerLookupOptionsQueryValidator()
    {
        RuleFor(x => x.PageNumber).GreaterThanOrEqualTo(1).When(x => x.PageNumber.HasValue);
        RuleFor(x => x.PageSize).InclusiveBetween(1, 200).When(x => x.PageSize.HasValue);
    }
}

public sealed class GetWorkerLookupOptionsQueryHandler(PeopleDbContext dbContext)
    : IRequestHandler<GetWorkerLookupOptionsQuery, PagedResponse<UnifiedOptionItemDto>>
{
    public async ValueTask<PagedResponse<UnifiedOptionItemDto>> Handle(
        GetWorkerLookupOptionsQuery request,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(request);

        bool useILike = dbContext.Database.IsNpgsql();
        var rawPage = await dbContext.WorkRelationships
            .ApplySpecification(new WorkerLookupOptionsSpec(request, useILike))
            .ToPagedResponseAsync(request, cancellationToken)
            .ConfigureAwait(false);

        return rawPage.ToOptionPage();
    }
}

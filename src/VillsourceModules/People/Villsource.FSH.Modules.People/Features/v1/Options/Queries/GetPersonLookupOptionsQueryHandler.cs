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

public sealed class GetPersonLookupOptionsQueryValidator : AbstractValidator<GetPersonLookupOptionsQuery>
{
    public GetPersonLookupOptionsQueryValidator()
    {
        RuleFor(x => x.PageNumber).GreaterThanOrEqualTo(1).When(x => x.PageNumber.HasValue);
        RuleFor(x => x.PageSize).InclusiveBetween(1, 200).When(x => x.PageSize.HasValue);
    }
}

public sealed class GetPersonLookupOptionsQueryHandler(PeopleDbContext dbContext)
    : IRequestHandler<GetPersonLookupOptionsQuery, PagedResponse<UnifiedOptionItemDto>>
{
    public async ValueTask<PagedResponse<UnifiedOptionItemDto>> Handle(
        GetPersonLookupOptionsQuery request,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(request);

        bool useILike = dbContext.Database.IsNpgsql();
        var rawPage = await dbContext.Persons
            .ApplySpecification(new PersonLookupOptionsSpec(request, useILike))
            .ToPagedResponseAsync(request, cancellationToken)
            .ConfigureAwait(false);

        return rawPage.ToOptionPage();
    }
}

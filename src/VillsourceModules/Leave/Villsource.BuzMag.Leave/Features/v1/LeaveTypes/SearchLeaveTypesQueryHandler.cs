using FluentValidation;
using FSH.Framework.Shared.Persistence;
using Mediator;
using Microsoft.EntityFrameworkCore;
using Villsource.BuzMag.Leave.Contracts.v1.LeaveTypes;
using Villsource.BuzMag.Leave.Data;
using Villsource.BuzMag.Leave.Domain.LeaveTypes;
using Villsource.BuzMag.Leave.Features.v1.Shared;

namespace Villsource.BuzMag.Leave.Features.v1.LeaveTypes;

public sealed class SearchLeaveTypesQueryValidator : AbstractValidator<SearchLeaveTypesQuery>
{
    public SearchLeaveTypesQueryValidator()
    {
        RuleFor(x => x.PageNumber).GreaterThanOrEqualTo(1);
        RuleFor(x => x.PageSize).InclusiveBetween(1, 200);
    }
}

public sealed class SearchLeaveTypesQueryHandler(LeaveDbContext dbContext)
    : IQueryHandler<SearchLeaveTypesQuery, PagedResponse<LeaveTypeDto>>
{
    public async ValueTask<PagedResponse<LeaveTypeDto>> Handle(
        SearchLeaveTypesQuery query,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(query);

        IQueryable<LeaveType> source = dbContext.LeaveTypes.AsNoTracking();

        if (query.IsActive.HasValue)
        {
            source = source.Where(x => x.IsActive == query.IsActive.Value);
        }

        source = source.ApplyKeywordFilter(dbContext, query.Keyword);

        IQueryable<LeaveTypeDto> projected = LeaveTypeMapper.ProjectToDto(
            source.OrderBy(x => x.Code));

        return await PagedResponseHelper
            .CreateAsync(projected, query.PageNumber, query.PageSize, cancellationToken)
            .ConfigureAwait(false);
    }
}

using FluentValidation;
using FSH.Framework.Shared.Persistence;
using Mediator;
using Microsoft.EntityFrameworkCore;
using Villsource.BuzMag.Leave.Contracts.v1.LookupOptions;
using Villsource.BuzMag.Leave.Data;
using Villsource.BuzMag.Leave.Domain.LeaveTypes;
using Villsource.BuzMag.Leave.Features.v1.Shared;
using Villsource.ObjectValue;

namespace Villsource.BuzMag.Leave.Features.v1.LookupOptions;

public sealed class GetLeaveTypeLookupOptionsQueryValidator : AbstractValidator<GetLeaveTypeLookupOptionsQuery>
{
    public GetLeaveTypeLookupOptionsQueryValidator()
    {
        RuleFor(x => x.PageNumber).GreaterThanOrEqualTo(1);
        RuleFor(x => x.PageSize).InclusiveBetween(1, 200);
    }
}

public sealed class GetLeaveTypeLookupOptionsQueryHandler(LeaveDbContext dbContext)
    : IRequestHandler<GetLeaveTypeLookupOptionsQuery, PagedResponse<UnifiedOptionItemDto>>
{
    public async ValueTask<PagedResponse<UnifiedOptionItemDto>> Handle(
        GetLeaveTypeLookupOptionsQuery request,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(request);
        (int page, int size) = LeaveSearchFilterExtensions.NormalizePaging(request.PageNumber, request.PageSize);

        IQueryable<LeaveType> src = dbContext.LeaveTypes.AsNoTracking();
        if (request.IsActive.HasValue)
        {
            src = src.Where(x => x.IsActive == request.IsActive.Value);
        }

        src = src.ApplyKeywordFilter(dbContext, request.Keyword);

        IQueryable<LeaveTypeLookupRow> projected = src
            .OrderBy(x => x.Code)
            .Select(x => new LeaveTypeLookupRow(
                x.ReferenceId, x.Code, x.Name, x.InternationalName, x.IsPaid,
                x.AllowFullDay, x.AllowHalfDay, x.AllowHour, x.RequiresAttachment, x.IsCompOff, x.IsActive));

        PagedResponse<LeaveTypeLookupRow> paged = await PagedResponseHelper
            .CreateAsync(projected, page, size, cancellationToken)
            .ConfigureAwait(false);

        return new PagedResponse<UnifiedOptionItemDto>
        {
            Items = paged.Items.Select(LeaveLookupOptionMapper.ToOptionItem).ToList(),
            PageNumber = paged.PageNumber,
            PageSize = paged.PageSize,
            TotalCount = paged.TotalCount,
            TotalPages = paged.TotalPages
        };
    }
}

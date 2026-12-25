using FluentValidation;
using FSH.Framework.Shared.Persistence;
using Mediator;
using Microsoft.EntityFrameworkCore;
using Villsource.BuzMag.Leave.Contracts.v1.LookupOptions;
using Villsource.BuzMag.Leave.Data;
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
        int page = request.PageNumber < 1 ? 1 : request.PageNumber;
        int size = request.PageSize is < 1 or > 200 ? 20 : request.PageSize;

        var src = dbContext.LeaveTypes.AsNoTracking().AsQueryable();
        if (request.IsActive.HasValue)
        {
            src = src.Where(x => x.IsActive == request.IsActive.Value);
        }

        if (!string.IsNullOrWhiteSpace(request.Keyword))
        {
            string kw = request.Keyword.Trim();
            src = dbContext.Database.IsNpgsql()
                ? src.Where(x => EF.Functions.ILike(x.Code, $"%{kw}%") || EF.Functions.ILike(x.Name, $"%{kw}%"))
                : src.Where(x => x.Code.Contains(kw, StringComparison.OrdinalIgnoreCase) || x.Name.Contains(kw, StringComparison.OrdinalIgnoreCase));
        }

        long total = await src.LongCountAsync(cancellationToken).ConfigureAwait(false);
        var rows = await src
            .OrderBy(x => x.Code)
            .Skip((page - 1) * size)
            .Take(size)
            .Select(x => new
            {
                x.ReferenceId,
                x.Code,
                x.Name,
                x.InternationalName,
                x.IsPaid,
                x.AllowFullDay,
                x.AllowHalfDay,
                x.AllowHour,
                x.RequiresAttachment,
                x.IsCompOff,
                x.IsActive
            })
            .ToListAsync(cancellationToken)
            .ConfigureAwait(false);

        int totalPages = (int)Math.Ceiling(total / (double)size);
        return new PagedResponse<UnifiedOptionItemDto>
        {
            Items = rows.Select(x => new UnifiedOptionItemDto(
                x.ReferenceId,
                $"{x.Code} - {x.Name}",
                x.InternationalName,
                !x.IsActive,
                new Dictionary<string, object>
                {
                    ["refId"] = x.ReferenceId,
                    ["code"] = x.Code,
                    ["internationalName"] = x.InternationalName ?? string.Empty,
                    ["isPaid"] = x.IsPaid,
                    ["allowFullDay"] = x.AllowFullDay,
                    ["allowHalfDay"] = x.AllowHalfDay,
                    ["allowHour"] = x.AllowHour,
                    ["requiresAttachment"] = x.RequiresAttachment,
                    ["isCompOff"] = x.IsCompOff,
                    ["isActive"] = x.IsActive
                })).ToList(),
            PageNumber = page,
            PageSize = size,
            TotalCount = total,
            TotalPages = totalPages
        };
    }
}

public sealed class GetLeavePolicyLookupOptionsQueryValidator : AbstractValidator<GetLeavePolicyLookupOptionsQuery>
{
    public GetLeavePolicyLookupOptionsQueryValidator()
    {
        RuleFor(x => x.PageNumber).GreaterThanOrEqualTo(1);
        RuleFor(x => x.PageSize).InclusiveBetween(1, 200);
    }
}

public sealed class GetLeavePolicyLookupOptionsQueryHandler(LeaveDbContext dbContext)
    : IRequestHandler<GetLeavePolicyLookupOptionsQuery, PagedResponse<UnifiedOptionItemDto>>
{
    public async ValueTask<PagedResponse<UnifiedOptionItemDto>> Handle(
        GetLeavePolicyLookupOptionsQuery request,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(request);
        int page = request.PageNumber < 1 ? 1 : request.PageNumber;
        int size = request.PageSize is < 1 or > 200 ? 20 : request.PageSize;

        var src = dbContext.LeavePolicies.AsNoTracking().AsQueryable();

        if (!string.IsNullOrWhiteSpace(request.LeaveTypeRefId))
        {
            string ltRefId = request.LeaveTypeRefId.Trim();
            Guid? leaveTypeId = await dbContext.LeaveTypes
                .AsNoTracking()
                .Where(x => x.ReferenceId == ltRefId)
                .Select(x => (Guid?)x.Id)
                .FirstOrDefaultAsync(cancellationToken)
                .ConfigureAwait(false);

            if (!leaveTypeId.HasValue)
            {
                return new PagedResponse<UnifiedOptionItemDto>
                {
                    Items = [],
                    PageNumber = page,
                    PageSize = size,
                    TotalCount = 0,
                    TotalPages = 0
                };
            }

            src = src.Where(x => x.LeaveTypeId == leaveTypeId.Value);
        }

        if (request.IsActive.HasValue)
        {
            src = src.Where(x => x.IsActive == request.IsActive.Value);
        }

        if (!string.IsNullOrWhiteSpace(request.Keyword))
        {
            string kw = request.Keyword.Trim();
            src = dbContext.Database.IsNpgsql()
                ? src.Where(x => EF.Functions.ILike(x.Code, $"%{kw}%") || EF.Functions.ILike(x.Name, $"%{kw}%"))
                : src.Where(x => x.Code.Contains(kw, StringComparison.OrdinalIgnoreCase) || x.Name.Contains(kw, StringComparison.OrdinalIgnoreCase));
        }

        long total = await src.LongCountAsync(cancellationToken).ConfigureAwait(false);
        var rows = await src
            .OrderBy(x => x.Code)
            .Skip((page - 1) * size)
            .Take(size)
            .Select(x => new
            {
                x.ReferenceId,
                x.Code,
                x.Name,
                x.LeaveTypeId,
                AccrualTypeKey = x.AccrualType.Key,
                x.IsActive
            })
            .ToListAsync(cancellationToken)
            .ConfigureAwait(false);

        var typeIds = rows.Select(x => x.LeaveTypeId).Distinct().ToList();
        var typeRefMap = typeIds.Count == 0
            ? new Dictionary<Guid, string>()
            : await dbContext.LeaveTypes
                .AsNoTracking()
                .Where(x => typeIds.Contains(x.Id))
                .ToDictionaryAsync(x => x.Id, x => x.ReferenceId, cancellationToken)
                .ConfigureAwait(false);

        int totalPages = (int)Math.Ceiling(total / (double)size);
        return new PagedResponse<UnifiedOptionItemDto>
        {
            Items = rows.Select(x => new UnifiedOptionItemDto(
                x.ReferenceId,
                $"{x.Code} - {x.Name}",
                x.AccrualTypeKey,
                !x.IsActive,
                new Dictionary<string, object>
                {
                    ["refId"] = x.ReferenceId,
                    ["code"] = x.Code,
                    ["leaveTypeRefId"] = typeRefMap.GetValueOrDefault(x.LeaveTypeId, string.Empty),
                    ["accrualType"] = x.AccrualTypeKey,
                    ["isActive"] = x.IsActive
                })).ToList(),
            PageNumber = page,
            PageSize = size,
            TotalCount = total,
            TotalPages = totalPages
        };
    }
}

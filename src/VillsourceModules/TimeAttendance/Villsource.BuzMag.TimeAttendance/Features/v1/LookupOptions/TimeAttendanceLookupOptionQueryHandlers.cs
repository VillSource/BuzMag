using FluentValidation;
using FSH.Framework.Shared.Persistence;
using Mediator;
using Microsoft.EntityFrameworkCore;
using Villsource.BuzMag.TimeAttendance.Contracts.Constants;
using Villsource.BuzMag.TimeAttendance.Contracts.v1.LookupOptions;
using Villsource.BuzMag.TimeAttendance.Data;
using Villsource.ObjectValue;

namespace Villsource.BuzMag.TimeAttendance.Features.v1.LookupOptions;

public sealed class GetShiftLookupOptionsQueryValidator : AbstractValidator<GetShiftLookupOptionsQuery>
{
    public GetShiftLookupOptionsQueryValidator()
    {
        RuleFor(x => x.PageNumber).GreaterThanOrEqualTo(1);
        RuleFor(x => x.PageSize).InclusiveBetween(1, 200);
    }
}

public sealed class GetShiftLookupOptionsQueryHandler(TimeAttendanceDbContext dbContext)
    : IRequestHandler<GetShiftLookupOptionsQuery, PagedResponse<UnifiedOptionItemDto>>
{
    public async ValueTask<PagedResponse<UnifiedOptionItemDto>> Handle(
        GetShiftLookupOptionsQuery request,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(request);
        int page = request.PageNumber < 1 ? 1 : request.PageNumber;
        int size = request.PageSize is < 1 or > 200 ? 20 : request.PageSize;

        var src = dbContext.ShiftDefinitions.AsNoTracking().AsQueryable();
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
                x.StartTime,
                x.EndTime,
                x.ExpectedWorkMinutes,
                x.CrossesMidnight,
                x.ColorHex,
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
                $"{x.StartTime:HH\\:mm}–{x.EndTime:HH\\:mm} ({x.ExpectedWorkMinutes} min)",
                !x.IsActive,
                new Dictionary<string, object>
                {
                    ["refId"] = x.ReferenceId,
                    ["code"] = x.Code,
                    ["startTime"] = x.StartTime.ToString("HH:mm:ss", System.Globalization.CultureInfo.InvariantCulture),
                    ["endTime"] = x.EndTime.ToString("HH:mm:ss", System.Globalization.CultureInfo.InvariantCulture),
                    ["expectedWorkMinutes"] = x.ExpectedWorkMinutes,
                    ["crossesMidnight"] = x.CrossesMidnight,
                    ["colorHex"] = x.ColorHex ?? string.Empty,
                    ["isActive"] = x.IsActive
                })).ToList(),
            PageNumber = page,
            PageSize = size,
            TotalCount = total,
            TotalPages = totalPages
        };
    }
}

public sealed class GetWorkScheduleTemplateLookupOptionsQueryValidator : AbstractValidator<GetWorkScheduleTemplateLookupOptionsQuery>
{
    public GetWorkScheduleTemplateLookupOptionsQueryValidator()
    {
        RuleFor(x => x.PageNumber).GreaterThanOrEqualTo(1);
        RuleFor(x => x.PageSize).InclusiveBetween(1, 200);
        RuleFor(x => x.ScheduleMode)
            .Must(ScheduleMode.IsValidKey)
            .When(x => !string.IsNullOrWhiteSpace(x.ScheduleMode))
            .WithMessage($"ScheduleMode must be one of: {ScheduleMode.AllowedKeysDescription}.");
    }
}

public sealed class GetWorkScheduleTemplateLookupOptionsQueryHandler(TimeAttendanceDbContext dbContext)
    : IRequestHandler<GetWorkScheduleTemplateLookupOptionsQuery, PagedResponse<UnifiedOptionItemDto>>
{
    public async ValueTask<PagedResponse<UnifiedOptionItemDto>> Handle(
        GetWorkScheduleTemplateLookupOptionsQuery request,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(request);
        int page = request.PageNumber < 1 ? 1 : request.PageNumber;
        int size = request.PageSize is < 1 or > 200 ? 20 : request.PageSize;

        var src = dbContext.WorkScheduleTemplates.AsNoTracking().AsQueryable();
        if (request.IsActive.HasValue)
        {
            src = src.Where(x => x.IsActive == request.IsActive.Value);
        }

        if (!string.IsNullOrWhiteSpace(request.ScheduleMode))
        {
            var mode = ScheduleMode.FromKey(request.ScheduleMode);
            src = src.Where(x => x.ScheduleMode == mode);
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
                ScheduleModeKey = x.ScheduleMode.Key,
                HolidayBehaviorKey = x.HolidayBehavior.Key,
                x.CycleLengthDays,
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
                $"{x.ScheduleModeKey} / {x.HolidayBehaviorKey}",
                !x.IsActive,
                new Dictionary<string, object>
                {
                    ["refId"] = x.ReferenceId,
                    ["code"] = x.Code,
                    ["scheduleMode"] = x.ScheduleModeKey,
                    ["holidayBehavior"] = x.HolidayBehaviorKey,
                    ["cycleLengthDays"] = x.CycleLengthDays ?? 0,
                    ["isActive"] = x.IsActive
                })).ToList(),
            PageNumber = page,
            PageSize = size,
            TotalCount = total,
            TotalPages = totalPages
        };
    }
}

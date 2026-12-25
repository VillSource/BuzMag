using System.Net;
using FluentValidation;
using FSH.Framework.Core.Exceptions;
using FSH.Framework.Persistence;
using FSH.Framework.Shared.Persistence;
using Mediator;
using Microsoft.EntityFrameworkCore;
using Villsource.BuzMag.TimeAttendance.Contracts.Constants;
using Villsource.BuzMag.TimeAttendance.Contracts.v1.ScheduleTemplates;
using Villsource.BuzMag.TimeAttendance.Data;
using Villsource.BuzMag.TimeAttendance.Domain;
using Villsource.BuzMag.TimeAttendance.Domain.Schedules;

namespace Villsource.BuzMag.TimeAttendance.Features.v1.ScheduleTemplates;

public sealed class CreateWorkScheduleTemplateCommandValidator : AbstractValidator<CreateWorkScheduleTemplateCommand>
{
    public CreateWorkScheduleTemplateCommandValidator()
    {
        RuleFor(x => x.Code).NotEmpty().MaximumLength(TimeAttendanceRules.MaxCodeLength);
        RuleFor(x => x.Name).NotEmpty().MaximumLength(TimeAttendanceRules.MaxNameLength);
        RuleFor(x => x.ScheduleMode).Must(ScheduleMode.IsValidKey)
            .WithMessage($"ScheduleMode must be one of: {ScheduleMode.AllowedKeysDescription}.");
        RuleFor(x => x.HolidayBehavior).Must(HolidayBehavior.IsValidKey)
            .WithMessage($"HolidayBehavior must be one of: {HolidayBehavior.AllowedKeysDescription}.");
        RuleFor(x => x.CycleLengthDays).GreaterThanOrEqualTo(1).When(x => x.CycleLengthDays.HasValue);
    }
}

public sealed class CreateWorkScheduleTemplateCommandHandler(TimeAttendanceDbContext dbContext)
    : ICommandHandler<CreateWorkScheduleTemplateCommand, string>
{
    public async ValueTask<string> Handle(CreateWorkScheduleTemplateCommand command, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(command);

        string normalizedCode = TimeAttendanceRules.NormalizeCode(command.Code, nameof(command.Code));
        bool exists = await dbContext.WorkScheduleTemplates
            .AnyAsync(x => x.Code == normalizedCode, cancellationToken)
            .ConfigureAwait(false);

        if (exists)
        {
            throw new CustomException($"Work schedule template with code '{normalizedCode}' already exists.", [], HttpStatusCode.Conflict);
        }

        var entity = WorkScheduleTemplate.Create(
            command.Code,
            command.Name,
            ScheduleMode.FromKey(command.ScheduleMode),
            HolidayBehavior.FromKey(command.HolidayBehavior),
            command.CycleLengthDays);

        if (command.PatternDays is { Count: > 0 })
        {
            var resolvedDays = await ResolvePatternDaysAsync(dbContext, command.PatternDays, cancellationToken)
                .ConfigureAwait(false);
            entity.SetPatternDays(resolvedDays);
        }

        await dbContext.WorkScheduleTemplates.AddAsync(entity, cancellationToken).ConfigureAwait(false);
        await dbContext.SaveChangesAsync(cancellationToken).ConfigureAwait(false);
        return entity.ReferenceId;
    }

    internal static async Task<List<(int DayIndex, bool IsWeeklyOff, Guid? ShiftDefinitionId)>> ResolvePatternDaysAsync(
        TimeAttendanceDbContext dbContext,
        IReadOnlyCollection<PatternDayInput> days,
        CancellationToken cancellationToken)
    {
        var shiftRefIds = days
            .Where(d => !d.IsWeeklyOff && !string.IsNullOrWhiteSpace(d.ShiftDefinitionRefId))
            .Select(d => d.ShiftDefinitionRefId!.Trim())
            .Distinct(StringComparer.Ordinal)
            .ToArray();

        Dictionary<string, Guid> shiftIdByRefId = shiftRefIds.Length == 0
            ? new Dictionary<string, Guid>(StringComparer.Ordinal)
            : await dbContext.ShiftDefinitions
                .AsNoTracking()
                .Where(s => shiftRefIds.Contains(s.ReferenceId))
                .ToDictionaryAsync(s => s.ReferenceId, s => s.Id, StringComparer.Ordinal, cancellationToken)
                .ConfigureAwait(false);

        if (shiftIdByRefId.Count != shiftRefIds.Length)
        {
            throw new CustomException("One or more referenced ShiftDefinitionRefIds do not exist.", [], HttpStatusCode.BadRequest);
        }

        var resolved = new List<(int DayIndex, bool IsWeeklyOff, Guid? ShiftDefinitionId)>(days.Count);
        foreach (PatternDayInput day in days)
        {
            Guid? shiftId = null;
            if (!day.IsWeeklyOff)
            {
                if (string.IsNullOrWhiteSpace(day.ShiftDefinitionRefId))
                {
                    throw new CustomException("ShiftDefinitionRefId is required when IsWeeklyOff is false.", [], HttpStatusCode.BadRequest);
                }

                shiftId = shiftIdByRefId[day.ShiftDefinitionRefId.Trim()];
            }
            else if (!string.IsNullOrWhiteSpace(day.ShiftDefinitionRefId))
            {
                throw new CustomException("ShiftDefinitionRefId must be null when IsWeeklyOff is true.", [], HttpStatusCode.BadRequest);
            }

            resolved.Add((day.DayIndex, day.IsWeeklyOff, shiftId));
        }

        return resolved;
    }
}

public sealed class UpdateWorkScheduleTemplateCommandValidator : AbstractValidator<UpdateWorkScheduleTemplateCommand>
{
    public UpdateWorkScheduleTemplateCommandValidator()
    {
        RuleFor(x => x.RefId).NotEmpty();
        RuleFor(x => x.Name).NotEmpty().MaximumLength(TimeAttendanceRules.MaxNameLength);
        RuleFor(x => x.ScheduleMode).Must(ScheduleMode.IsValidKey)
            .WithMessage($"ScheduleMode must be one of: {ScheduleMode.AllowedKeysDescription}.");
        RuleFor(x => x.HolidayBehavior).Must(HolidayBehavior.IsValidKey)
            .WithMessage($"HolidayBehavior must be one of: {HolidayBehavior.AllowedKeysDescription}.");
        RuleFor(x => x.CycleLengthDays).GreaterThanOrEqualTo(1).When(x => x.CycleLengthDays.HasValue);
    }
}

public sealed class UpdateWorkScheduleTemplateCommandHandler(TimeAttendanceDbContext dbContext)
    : ICommandHandler<UpdateWorkScheduleTemplateCommand, Unit>
{
    public async ValueTask<Unit> Handle(UpdateWorkScheduleTemplateCommand command, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(command);

        string refId = command.RefId.Trim();
        var entity = await dbContext.WorkScheduleTemplates
            .Include(x => x.PatternDays)
            .FirstOrDefaultAsync(x => x.ReferenceId == refId, cancellationToken)
            .ConfigureAwait(false)
            ?? throw new NotFoundException($"Work schedule template '{refId}' was not found.");

        entity.Update(
            command.Name,
            ScheduleMode.FromKey(command.ScheduleMode),
            HolidayBehavior.FromKey(command.HolidayBehavior),
            command.CycleLengthDays);

        await dbContext.SaveChangesAsync(cancellationToken).ConfigureAwait(false);
        return Unit.Value;
    }
}

public sealed class ReplaceSchedulePatternDaysCommandValidator : AbstractValidator<ReplaceSchedulePatternDaysCommand>
{
    public ReplaceSchedulePatternDaysCommandValidator()
    {
        RuleFor(x => x.WorkScheduleTemplateRefId).NotEmpty();
        RuleFor(x => x.PatternDays).NotNull();
    }
}

public sealed class ReplaceSchedulePatternDaysCommandHandler(TimeAttendanceDbContext dbContext)
    : ICommandHandler<ReplaceSchedulePatternDaysCommand, Unit>
{
    public async ValueTask<Unit> Handle(ReplaceSchedulePatternDaysCommand command, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(command);

        var entity = await dbContext.WorkScheduleTemplates
            .Include(x => x.PatternDays)
            .FirstOrDefaultAsync(x => x.ReferenceId == command.WorkScheduleTemplateRefId, cancellationToken)
            .ConfigureAwait(false)
            ?? throw new NotFoundException($"Work schedule template '{command.WorkScheduleTemplateRefId}' was not found.");

        var resolvedDays = await CreateWorkScheduleTemplateCommandHandler
            .ResolvePatternDaysAsync(dbContext, command.PatternDays, cancellationToken)
            .ConfigureAwait(false);

        entity.SetPatternDays(resolvedDays);
        await dbContext.SaveChangesAsync(cancellationToken).ConfigureAwait(false);
        return Unit.Value;
    }
}

public sealed class ActivateWorkScheduleTemplateCommandValidator : AbstractValidator<ActivateWorkScheduleTemplateCommand>
{
    public ActivateWorkScheduleTemplateCommandValidator() => RuleFor(x => x.RefId).NotEmpty();
}

public sealed class ActivateWorkScheduleTemplateCommandHandler(TimeAttendanceDbContext dbContext)
    : ICommandHandler<ActivateWorkScheduleTemplateCommand, Unit>
{
    public async ValueTask<Unit> Handle(ActivateWorkScheduleTemplateCommand command, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(command);

        var entity = await dbContext.WorkScheduleTemplates
            .FirstOrDefaultAsync(x => x.ReferenceId == command.RefId, cancellationToken)
            .ConfigureAwait(false)
            ?? throw new NotFoundException($"Work schedule template '{command.RefId}' was not found.");

        entity.Activate();
        await dbContext.SaveChangesAsync(cancellationToken).ConfigureAwait(false);
        return Unit.Value;
    }
}

public sealed class DeactivateWorkScheduleTemplateCommandValidator : AbstractValidator<DeactivateWorkScheduleTemplateCommand>
{
    public DeactivateWorkScheduleTemplateCommandValidator() => RuleFor(x => x.RefId).NotEmpty();
}

public sealed class DeactivateWorkScheduleTemplateCommandHandler(TimeAttendanceDbContext dbContext)
    : ICommandHandler<DeactivateWorkScheduleTemplateCommand, Unit>
{
    public async ValueTask<Unit> Handle(DeactivateWorkScheduleTemplateCommand command, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(command);

        var entity = await dbContext.WorkScheduleTemplates
            .FirstOrDefaultAsync(x => x.ReferenceId == command.RefId, cancellationToken)
            .ConfigureAwait(false)
            ?? throw new NotFoundException($"Work schedule template '{command.RefId}' was not found.");

        entity.Deactivate();
        await dbContext.SaveChangesAsync(cancellationToken).ConfigureAwait(false);
        return Unit.Value;
    }
}

public sealed class DeleteWorkScheduleTemplateCommandValidator : AbstractValidator<DeleteWorkScheduleTemplateCommand>
{
    public DeleteWorkScheduleTemplateCommandValidator() => RuleFor(x => x.RefId).NotEmpty();
}

public sealed class DeleteWorkScheduleTemplateCommandHandler(TimeAttendanceDbContext dbContext)
    : ICommandHandler<DeleteWorkScheduleTemplateCommand, Unit>
{
    public async ValueTask<Unit> Handle(DeleteWorkScheduleTemplateCommand command, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(command);

        string refId = command.RefId.Trim();
        var entity = await dbContext.WorkScheduleTemplates
            .FirstOrDefaultAsync(x => x.ReferenceId == refId, cancellationToken)
            .ConfigureAwait(false)
            ?? throw new NotFoundException($"Work schedule template '{refId}' was not found.");

        bool hasAssignments = await dbContext.EmployeeScheduleAssignments
            .AsNoTracking()
            .AnyAsync(a => a.WorkScheduleTemplateId == entity.Id, cancellationToken)
            .ConfigureAwait(false);

        if (hasAssignments)
        {
            throw new CustomException(
                $"Work schedule template '{entity.Code}' cannot be deleted because it is referenced by active employee schedule assignments.",
                [],
                HttpStatusCode.Conflict);
        }

        entity.Delete(deletedBy: null);
        await dbContext.SaveChangesAsync(cancellationToken).ConfigureAwait(false);
        return Unit.Value;
    }
}

public sealed class GetWorkScheduleTemplateByRefIdQueryHandler(TimeAttendanceDbContext dbContext)
    : IQueryHandler<GetWorkScheduleTemplateByRefIdQuery, WorkScheduleTemplateDto>
{
    public async ValueTask<WorkScheduleTemplateDto> Handle(
        GetWorkScheduleTemplateByRefIdQuery query,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(query);

        var entity = await dbContext.WorkScheduleTemplates
            .AsNoTracking()
            .Include(x => x.PatternDays)
            .FirstOrDefaultAsync(x => x.ReferenceId == query.RefId, cancellationToken)
            .ConfigureAwait(false)
            ?? throw new NotFoundException($"Work schedule template '{query.RefId}' was not found.");

        var shiftIds = entity.PatternDays
            .Where(d => d.ShiftDefinitionId.HasValue)
            .Select(d => d.ShiftDefinitionId!.Value)
            .Distinct()
            .ToArray();

        Dictionary<Guid, string> shiftRefById = shiftIds.Length == 0
            ? []
            : await dbContext.ShiftDefinitions
                .AsNoTracking()
                .Where(s => shiftIds.Contains(s.Id))
                .ToDictionaryAsync(s => s.Id, s => s.ReferenceId, cancellationToken)
                .ConfigureAwait(false);

        var patternDays = entity.PatternDays
            .OrderBy(d => d.DayIndex)
            .Select(d => new WorkSchedulePatternDayDto(
                d.ReferenceId,
                d.DayIndex,
                d.IsWeeklyOff,
                d.ShiftDefinitionId.HasValue && shiftRefById.TryGetValue(d.ShiftDefinitionId.Value, out string? sRef)
                    ? sRef
                    : null))
            .ToList();

        return new WorkScheduleTemplateDto(
            entity.ReferenceId,
            entity.Code,
            entity.Name,
            entity.ScheduleMode.Key,
            entity.HolidayBehavior.Key,
            entity.CycleLengthDays,
            entity.IsActive,
            patternDays);
    }
}

public sealed class SearchWorkScheduleTemplatesQueryValidator : AbstractValidator<SearchWorkScheduleTemplatesQuery>
{
    public SearchWorkScheduleTemplatesQueryValidator()
    {
        RuleFor(x => x.PageNumber).GreaterThanOrEqualTo(1).When(x => x.PageNumber.HasValue);
        RuleFor(x => x.PageSize).InclusiveBetween(1, 200).When(x => x.PageSize.HasValue);
        RuleFor(x => x.ScheduleMode)
            .Must(ScheduleMode.IsValidKey)
            .When(x => !string.IsNullOrWhiteSpace(x.ScheduleMode))
            .WithMessage($"ScheduleMode must be one of: {ScheduleMode.AllowedKeysDescription}.");
    }
}

public sealed class SearchWorkScheduleTemplatesQueryHandler(TimeAttendanceDbContext dbContext)
    : IQueryHandler<SearchWorkScheduleTemplatesQuery, PagedResponse<WorkScheduleTemplateSummaryDto>>
{
    public async ValueTask<PagedResponse<WorkScheduleTemplateSummaryDto>> Handle(
        SearchWorkScheduleTemplatesQuery query,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(query);

        IQueryable<WorkScheduleTemplate> q = dbContext.WorkScheduleTemplates.AsNoTracking();

        if (query.IsActive.HasValue)
        {
            q = q.Where(x => x.IsActive == query.IsActive.Value);
        }

        if (!string.IsNullOrWhiteSpace(query.ScheduleMode))
        {
            var mode = ScheduleMode.FromKey(query.ScheduleMode);
            q = q.Where(x => x.ScheduleMode == mode);
        }

        if (!string.IsNullOrWhiteSpace(query.Keyword))
        {
            string kw = query.Keyword.Trim();
            if (dbContext.Database.IsNpgsql())
            {
                string pattern = $"%{kw}%";
                q = q.Where(x => EF.Functions.ILike(x.Code, pattern) || EF.Functions.ILike(x.Name, pattern));
            }
            else
            {
                q = q.Where(x => x.Code.Contains(kw, StringComparison.OrdinalIgnoreCase) || x.Name.Contains(kw, StringComparison.OrdinalIgnoreCase));
            }
        }

        return await q
            .OrderBy(x => x.Code)
            .Select(x => new WorkScheduleTemplateSummaryDto(
                x.ReferenceId,
                x.Code,
                x.Name,
                x.ScheduleMode.Key,
                x.HolidayBehavior.Key,
                x.CycleLengthDays,
                x.IsActive))
            .ToPagedResponseAsync(query, cancellationToken)
            .ConfigureAwait(false);
    }
}

using System.Net;
using FluentValidation;
using FSH.Framework.Core.Exceptions;
using FSH.Framework.Persistence;
using FSH.Framework.Shared.Persistence;
using Mediator;
using Microsoft.EntityFrameworkCore;
using Villsource.BuzMag.TimeAttendance.Contracts.v1.Shifts;
using Villsource.BuzMag.TimeAttendance.Data;
using Villsource.BuzMag.TimeAttendance.Domain;
using Villsource.BuzMag.TimeAttendance.Domain.Shifts;

namespace Villsource.BuzMag.TimeAttendance.Features.v1.Shifts;

public sealed class CreateShiftDefinitionCommandValidator : AbstractValidator<CreateShiftDefinitionCommand>
{
    public CreateShiftDefinitionCommandValidator()
    {
        RuleFor(x => x.Code).NotEmpty().MaximumLength(TimeAttendanceRules.MaxCodeLength);
        RuleFor(x => x.Name).NotEmpty().MaximumLength(TimeAttendanceRules.MaxNameLength);
        RuleFor(x => x.BreakMinutes).GreaterThanOrEqualTo(0);
        RuleFor(x => x.ExpectedWorkMinutes).GreaterThan(0);
        RuleFor(x => x.ColorHex).MaximumLength(TimeAttendanceRules.MaxColorHexLength);
        RuleFor(x => x)
            .Must(x => x.CrossesMidnight ? x.EndTime <= x.StartTime : x.EndTime > x.StartTime)
            .WithMessage("EndTime must be after StartTime for same-day shifts, or on/before StartTime when CrossesMidnight is true.");
    }
}

public sealed class CreateShiftDefinitionCommandHandler(TimeAttendanceDbContext dbContext)
    : ICommandHandler<CreateShiftDefinitionCommand, string>
{
    public async ValueTask<string> Handle(CreateShiftDefinitionCommand command, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(command);

        string normalizedCode = TimeAttendanceRules.NormalizeCode(command.Code, nameof(command.Code));
        bool exists = await dbContext.ShiftDefinitions
            .AnyAsync(x => x.Code == normalizedCode, cancellationToken)
            .ConfigureAwait(false);

        if (exists)
        {
            throw new CustomException($"Shift definition with code '{normalizedCode}' already exists.", [], HttpStatusCode.Conflict);
        }

        var entity = ShiftDefinition.Create(
            command.Code,
            command.Name,
            command.StartTime,
            command.EndTime,
            command.BreakMinutes,
            command.ExpectedWorkMinutes,
            command.CrossesMidnight,
            command.FirstHalfEndTime,
            command.SecondHalfStartTime,
            command.ColorHex);

        await dbContext.ShiftDefinitions.AddAsync(entity, cancellationToken).ConfigureAwait(false);
        await dbContext.SaveChangesAsync(cancellationToken).ConfigureAwait(false);
        return entity.ReferenceId;
    }
}

public sealed class UpdateShiftDefinitionCommandValidator : AbstractValidator<UpdateShiftDefinitionCommand>
{
    public UpdateShiftDefinitionCommandValidator()
    {
        RuleFor(x => x.RefId).NotEmpty();
        RuleFor(x => x.Name).NotEmpty().MaximumLength(TimeAttendanceRules.MaxNameLength);
        RuleFor(x => x.BreakMinutes).GreaterThanOrEqualTo(0);
        RuleFor(x => x.ExpectedWorkMinutes).GreaterThan(0);
        RuleFor(x => x.ColorHex).MaximumLength(TimeAttendanceRules.MaxColorHexLength);
        RuleFor(x => x)
            .Must(x => x.CrossesMidnight ? x.EndTime <= x.StartTime : x.EndTime > x.StartTime)
            .WithMessage("EndTime must be after StartTime for same-day shifts, or on/before StartTime when CrossesMidnight is true.");
    }
}

public sealed class UpdateShiftDefinitionCommandHandler(TimeAttendanceDbContext dbContext)
    : ICommandHandler<UpdateShiftDefinitionCommand, Unit>
{
    public async ValueTask<Unit> Handle(UpdateShiftDefinitionCommand command, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(command);

        var entity = await dbContext.ShiftDefinitions
            .FirstOrDefaultAsync(x => x.ReferenceId == command.RefId, cancellationToken)
            .ConfigureAwait(false)
            ?? throw new NotFoundException($"Shift definition '{command.RefId}' was not found.");

        entity.Update(
            command.Name,
            command.StartTime,
            command.EndTime,
            command.BreakMinutes,
            command.ExpectedWorkMinutes,
            command.CrossesMidnight,
            command.FirstHalfEndTime,
            command.SecondHalfStartTime,
            command.ColorHex);

        await dbContext.SaveChangesAsync(cancellationToken).ConfigureAwait(false);
        return Unit.Value;
    }
}

public sealed class ActivateShiftDefinitionCommandValidator : AbstractValidator<ActivateShiftDefinitionCommand>
{
    public ActivateShiftDefinitionCommandValidator() => RuleFor(x => x.RefId).NotEmpty();
}

public sealed class ActivateShiftDefinitionCommandHandler(TimeAttendanceDbContext dbContext)
    : ICommandHandler<ActivateShiftDefinitionCommand, Unit>
{
    public async ValueTask<Unit> Handle(ActivateShiftDefinitionCommand command, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(command);

        var entity = await dbContext.ShiftDefinitions
            .FirstOrDefaultAsync(x => x.ReferenceId == command.RefId, cancellationToken)
            .ConfigureAwait(false)
            ?? throw new NotFoundException($"Shift definition '{command.RefId}' was not found.");

        entity.Activate();
        await dbContext.SaveChangesAsync(cancellationToken).ConfigureAwait(false);
        return Unit.Value;
    }
}

public sealed class DeactivateShiftDefinitionCommandValidator : AbstractValidator<DeactivateShiftDefinitionCommand>
{
    public DeactivateShiftDefinitionCommandValidator() => RuleFor(x => x.RefId).NotEmpty();
}

public sealed class DeactivateShiftDefinitionCommandHandler(TimeAttendanceDbContext dbContext)
    : ICommandHandler<DeactivateShiftDefinitionCommand, Unit>
{
    public async ValueTask<Unit> Handle(DeactivateShiftDefinitionCommand command, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(command);

        var entity = await dbContext.ShiftDefinitions
            .FirstOrDefaultAsync(x => x.ReferenceId == command.RefId, cancellationToken)
            .ConfigureAwait(false)
            ?? throw new NotFoundException($"Shift definition '{command.RefId}' was not found.");

        entity.Deactivate();
        await dbContext.SaveChangesAsync(cancellationToken).ConfigureAwait(false);
        return Unit.Value;
    }
}

public sealed class DeleteShiftDefinitionCommandValidator : AbstractValidator<DeleteShiftDefinitionCommand>
{
    public DeleteShiftDefinitionCommandValidator() => RuleFor(x => x.RefId).NotEmpty();
}

public sealed class DeleteShiftDefinitionCommandHandler(TimeAttendanceDbContext dbContext)
    : ICommandHandler<DeleteShiftDefinitionCommand, Unit>
{
    public async ValueTask<Unit> Handle(DeleteShiftDefinitionCommand command, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(command);

        string refId = command.RefId.Trim();
        var entity = await dbContext.ShiftDefinitions
            .FirstOrDefaultAsync(x => x.ReferenceId == refId, cancellationToken)
            .ConfigureAwait(false)
            ?? throw new NotFoundException($"Shift definition '{refId}' was not found.");

        bool inUseByPattern = await dbContext.WorkSchedulePatternDays
            .AsNoTracking()
            .AnyAsync(d => d.ShiftDefinitionId == entity.Id, cancellationToken)
            .ConfigureAwait(false);

        bool inUseByRoster = await dbContext.ShiftRosterEntries
            .AsNoTracking()
            .AnyAsync(r => r.ShiftDefinitionId == entity.Id, cancellationToken)
            .ConfigureAwait(false);

        if (inUseByPattern || inUseByRoster)
        {
            throw new CustomException(
                $"Shift definition '{entity.Code}' cannot be deleted because it is referenced by active schedule patterns or roster entries.",
                [],
                HttpStatusCode.Conflict);
        }

        entity.Delete(deletedBy: null);
        await dbContext.SaveChangesAsync(cancellationToken).ConfigureAwait(false);
        return Unit.Value;
    }
}

public sealed class GetShiftDefinitionByRefIdQueryHandler(TimeAttendanceDbContext dbContext)
    : IQueryHandler<GetShiftDefinitionByRefIdQuery, ShiftDefinitionDto>
{
    public async ValueTask<ShiftDefinitionDto> Handle(GetShiftDefinitionByRefIdQuery query, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(query);

        var dto = await dbContext.ShiftDefinitions
            .AsNoTracking()
            .Where(x => x.ReferenceId == query.RefId)
            .Select(x => new ShiftDefinitionDto(
                x.ReferenceId,
                x.Code,
                x.Name,
                x.StartTime,
                x.EndTime,
                x.BreakMinutes,
                x.ExpectedWorkMinutes,
                x.CrossesMidnight,
                x.FirstHalfEndTime,
                x.SecondHalfStartTime,
                x.ColorHex,
                x.IsActive))
            .FirstOrDefaultAsync(cancellationToken)
            .ConfigureAwait(false);

        return dto ?? throw new NotFoundException($"Shift definition '{query.RefId}' was not found.");
    }
}

public sealed class SearchShiftDefinitionsQueryValidator : AbstractValidator<SearchShiftDefinitionsQuery>
{
    public SearchShiftDefinitionsQueryValidator()
    {
        RuleFor(x => x.PageNumber).GreaterThanOrEqualTo(1).When(x => x.PageNumber.HasValue);
        RuleFor(x => x.PageSize).InclusiveBetween(1, 200).When(x => x.PageSize.HasValue);
    }
}

public sealed class SearchShiftDefinitionsQueryHandler(TimeAttendanceDbContext dbContext)
    : IQueryHandler<SearchShiftDefinitionsQuery, PagedResponse<ShiftDefinitionDto>>
{
    public async ValueTask<PagedResponse<ShiftDefinitionDto>> Handle(
        SearchShiftDefinitionsQuery query,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(query);

        IQueryable<ShiftDefinition> q = dbContext.ShiftDefinitions.AsNoTracking();

        if (query.IsActive.HasValue)
        {
            q = q.Where(x => x.IsActive == query.IsActive.Value);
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
            .Select(x => new ShiftDefinitionDto(
                x.ReferenceId,
                x.Code,
                x.Name,
                x.StartTime,
                x.EndTime,
                x.BreakMinutes,
                x.ExpectedWorkMinutes,
                x.CrossesMidnight,
                x.FirstHalfEndTime,
                x.SecondHalfStartTime,
                x.ColorHex,
                x.IsActive))
            .ToPagedResponseAsync(query, cancellationToken)
            .ConfigureAwait(false);
    }
}

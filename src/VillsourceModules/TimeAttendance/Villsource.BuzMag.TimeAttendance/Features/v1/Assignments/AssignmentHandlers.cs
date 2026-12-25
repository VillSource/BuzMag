using System.Net;
using FluentValidation;
using FSH.Framework.Core.Exceptions;
using Mediator;
using Microsoft.EntityFrameworkCore;
using Villsource.BuzMag.TimeAttendance.Contracts.Constants;
using Villsource.BuzMag.TimeAttendance.Contracts.v1.Assignments;
using Villsource.BuzMag.TimeAttendance.Data;
using Villsource.BuzMag.TimeAttendance.Domain;
using Villsource.BuzMag.TimeAttendance.Domain.Assignments;

namespace Villsource.BuzMag.TimeAttendance.Features.v1.Assignments;

public sealed class AssignEmployeeScheduleCommandValidator : AbstractValidator<AssignEmployeeScheduleCommand>
{
    public AssignEmployeeScheduleCommandValidator()
    {
        RuleFor(x => x.EmployeeRefId).NotEmpty().MaximumLength(TimeAttendanceRules.MaxRefIdLength);
        RuleFor(x => x.WorkScheduleTemplateRefId).NotEmpty().MaximumLength(TimeAttendanceRules.MaxRefIdLength);
        RuleFor(x => x.HolidayCalendarOverrideRefId).MaximumLength(TimeAttendanceRules.MaxRefIdLength);
        RuleFor(x => x.EffectiveTo)
            .GreaterThanOrEqualTo(x => x.EffectiveFrom)
            .When(x => x.EffectiveTo.HasValue)
            .WithMessage("EffectiveTo must be greater than or equal to EffectiveFrom.");
    }
}

public sealed class AssignEmployeeScheduleCommandHandler(TimeAttendanceDbContext dbContext)
    : ICommandHandler<AssignEmployeeScheduleCommand, string>
{
    public async ValueTask<string> Handle(AssignEmployeeScheduleCommand command, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(command);

        string employeeRefId = command.EmployeeRefId.Trim();
        string templateRefId = command.WorkScheduleTemplateRefId.Trim();

        var template = await dbContext.WorkScheduleTemplates
            .AsNoTracking()
            .FirstOrDefaultAsync(x => x.ReferenceId == templateRefId, cancellationToken)
            .ConfigureAwait(false)
            ?? throw new NotFoundException($"Work schedule template '{templateRefId}' was not found.");

        if (template.ScheduleMode == ScheduleMode.RotatingCycle && command.CycleAnchorDate is null)
        {
            throw new CustomException(
                "CycleAnchorDate is required when assigning a ROTATING_CYCLE work schedule template.",
                [],
                HttpStatusCode.UnprocessableEntity);
        }

        await EnsureNoOverlapAsync(
            dbContext,
            employeeRefId,
            command.EffectiveFrom,
            command.EffectiveTo,
            excludeId: null,
            cancellationToken).ConfigureAwait(false);

        var entity = EmployeeScheduleAssignment.Create(
            employeeRefId,
            template.Id,
            command.EffectiveFrom,
            command.EffectiveTo,
            command.CycleAnchorDate,
            command.HolidayCalendarOverrideRefId);

        await dbContext.EmployeeScheduleAssignments.AddAsync(entity, cancellationToken).ConfigureAwait(false);
        await dbContext.SaveChangesAsync(cancellationToken).ConfigureAwait(false);
        return entity.ReferenceId;
    }

    internal static async Task EnsureNoOverlapAsync(
        TimeAttendanceDbContext dbContext,
        string employeeRefId,
        DateOnly newEffectiveFrom,
        DateOnly? newEffectiveTo,
        Guid? excludeId,
        CancellationToken cancellationToken)
    {
        DateOnly newEnd = newEffectiveTo ?? DateOnly.MaxValue;

        var existingQuery = dbContext.EmployeeScheduleAssignments
            .AsNoTracking()
            .Where(x => x.EmployeeRefId == employeeRefId);

        if (excludeId.HasValue)
        {
            existingQuery = existingQuery.Where(x => x.Id != excludeId.Value);
        }

        bool hasOverlap = await existingQuery
            .AnyAsync(
                x => x.EffectiveFrom <= newEnd && newEffectiveFrom <= (x.EffectiveTo ?? DateOnly.MaxValue),
                cancellationToken)
            .ConfigureAwait(false);

        if (hasOverlap)
        {
            throw new CustomException(
                $"Schedule assignment for employee '{employeeRefId}' overlaps an existing assignment.",
                [],
                HttpStatusCode.Conflict);
        }
    }
}

public sealed class UpdateEmployeeScheduleAssignmentCommandValidator : AbstractValidator<UpdateEmployeeScheduleAssignmentCommand>
{
    public UpdateEmployeeScheduleAssignmentCommandValidator()
    {
        RuleFor(x => x.RefId).NotEmpty();
        RuleFor(x => x.WorkScheduleTemplateRefId).NotEmpty().MaximumLength(TimeAttendanceRules.MaxRefIdLength);
        RuleFor(x => x.HolidayCalendarOverrideRefId).MaximumLength(TimeAttendanceRules.MaxRefIdLength);
        RuleFor(x => x.EffectiveTo)
            .GreaterThanOrEqualTo(x => x.EffectiveFrom)
            .When(x => x.EffectiveTo.HasValue)
            .WithMessage("EffectiveTo must be greater than or equal to EffectiveFrom.");
    }
}

public sealed class UpdateEmployeeScheduleAssignmentCommandHandler(TimeAttendanceDbContext dbContext)
    : ICommandHandler<UpdateEmployeeScheduleAssignmentCommand, Unit>
{
    public async ValueTask<Unit> Handle(UpdateEmployeeScheduleAssignmentCommand command, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(command);

        string refId = command.RefId.Trim();
        string templateRefId = command.WorkScheduleTemplateRefId.Trim();

        var entity = await dbContext.EmployeeScheduleAssignments
            .FirstOrDefaultAsync(x => x.ReferenceId == refId, cancellationToken)
            .ConfigureAwait(false)
            ?? throw new NotFoundException($"Employee schedule assignment '{refId}' was not found.");

        var template = await dbContext.WorkScheduleTemplates
            .AsNoTracking()
            .FirstOrDefaultAsync(x => x.ReferenceId == templateRefId, cancellationToken)
            .ConfigureAwait(false)
            ?? throw new NotFoundException($"Work schedule template '{templateRefId}' was not found.");

        if (template.ScheduleMode == ScheduleMode.RotatingCycle && command.CycleAnchorDate is null)
        {
            throw new CustomException(
                "CycleAnchorDate is required when assigning a ROTATING_CYCLE work schedule template.",
                [],
                HttpStatusCode.UnprocessableEntity);
        }

        await AssignEmployeeScheduleCommandHandler.EnsureNoOverlapAsync(
            dbContext,
            entity.EmployeeRefId,
            command.EffectiveFrom,
            command.EffectiveTo,
            excludeId: entity.Id,
            cancellationToken).ConfigureAwait(false);

        entity.Update(
            template.Id,
            command.EffectiveFrom,
            command.EffectiveTo,
            command.CycleAnchorDate,
            command.HolidayCalendarOverrideRefId);

        await dbContext.SaveChangesAsync(cancellationToken).ConfigureAwait(false);
        return Unit.Value;
    }
}

public sealed class DeleteEmployeeScheduleAssignmentCommandValidator : AbstractValidator<DeleteEmployeeScheduleAssignmentCommand>
{
    public DeleteEmployeeScheduleAssignmentCommandValidator() => RuleFor(x => x.RefId).NotEmpty();
}

public sealed class DeleteEmployeeScheduleAssignmentCommandHandler(TimeAttendanceDbContext dbContext)
    : ICommandHandler<DeleteEmployeeScheduleAssignmentCommand, Unit>
{
    public async ValueTask<Unit> Handle(DeleteEmployeeScheduleAssignmentCommand command, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(command);

        string refId = command.RefId.Trim();
        var entity = await dbContext.EmployeeScheduleAssignments
            .FirstOrDefaultAsync(x => x.ReferenceId == refId, cancellationToken)
            .ConfigureAwait(false)
            ?? throw new NotFoundException($"Employee schedule assignment '{refId}' was not found.");

        entity.Delete(deletedBy: null);
        await dbContext.SaveChangesAsync(cancellationToken).ConfigureAwait(false);
        return Unit.Value;
    }
}

public sealed class GetEmployeeScheduleAssignmentsQueryHandler(TimeAttendanceDbContext dbContext)
    : IQueryHandler<GetEmployeeScheduleAssignmentsQuery, IReadOnlyList<EmployeeScheduleAssignmentDto>>
{
    public async ValueTask<IReadOnlyList<EmployeeScheduleAssignmentDto>> Handle(
        GetEmployeeScheduleAssignmentsQuery query,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(query);

        string employeeRefId = query.EmployeeRefId.Trim();
        IQueryable<EmployeeScheduleAssignment> q = dbContext.EmployeeScheduleAssignments
            .AsNoTracking()
            .Where(x => x.EmployeeRefId == employeeRefId);

        if (query.ToDate.HasValue)
        {
            q = q.Where(x => x.EffectiveFrom <= query.ToDate.Value);
        }

        if (query.FromDate.HasValue)
        {
            q = q.Where(x => (x.EffectiveTo ?? DateOnly.MaxValue) >= query.FromDate.Value);
        }

        var assignments = await q
            .OrderByDescending(x => x.EffectiveFrom)
            .ToListAsync(cancellationToken)
            .ConfigureAwait(false);

        if (assignments.Count == 0)
        {
            return [];
        }

        var templateIds = assignments.Select(x => x.WorkScheduleTemplateId).Distinct().ToArray();
        var templates = await dbContext.WorkScheduleTemplates
            .AsNoTracking()
            .Where(t => templateIds.Contains(t.Id))
            .Select(t => new { t.Id, t.ReferenceId, t.Code, t.Name })
            .ToDictionaryAsync(t => t.Id, cancellationToken)
            .ConfigureAwait(false);

        return assignments
            .Select(a =>
            {
                templates.TryGetValue(a.WorkScheduleTemplateId, out var t);
                return new EmployeeScheduleAssignmentDto(
                    a.ReferenceId,
                    a.EmployeeRefId,
                    t?.ReferenceId ?? string.Empty,
                    t?.Code,
                    t?.Name,
                    a.HolidayCalendarOverrideRefId,
                    a.CycleAnchorDate,
                    a.EffectiveFrom,
                    a.EffectiveTo);
            })
            .ToList();
    }
}

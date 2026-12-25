using System.Net;
using FluentValidation;
using FSH.Framework.Core.Exceptions;
using Mediator;
using Microsoft.EntityFrameworkCore;
using Villsource.BuzMag.TimeAttendance.Contracts.Constants;
using Villsource.BuzMag.TimeAttendance.Contracts.v1.Roster;
using Villsource.BuzMag.TimeAttendance.Data;
using Villsource.BuzMag.TimeAttendance.Domain;
using Villsource.BuzMag.TimeAttendance.Domain.Roster;

namespace Villsource.BuzMag.TimeAttendance.Features.v1.Roster;

public sealed class UpsertShiftRosterEntryCommandValidator : AbstractValidator<UpsertShiftRosterEntryCommand>
{
    public UpsertShiftRosterEntryCommandValidator()
    {
        RuleFor(x => x.EmployeeRefId).NotEmpty().MaximumLength(TimeAttendanceRules.MaxRefIdLength);
        RuleFor(x => x.EntryType).Must(RosterEntryType.IsValidKey)
            .WithMessage($"EntryType must be one of: {RosterEntryType.AllowedKeysDescription}.");
        RuleFor(x => x.Note).MaximumLength(TimeAttendanceRules.MaxNoteLength);
    }
}

public sealed class UpsertShiftRosterEntryCommandHandler(TimeAttendanceDbContext dbContext)
    : ICommandHandler<UpsertShiftRosterEntryCommand, string>
{
    public async ValueTask<string> Handle(UpsertShiftRosterEntryCommand command, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(command);

        string employeeRefId = command.EmployeeRefId.Trim();
        var entryType = RosterEntryType.FromKey(command.EntryType);
        Guid? shiftDefinitionId = null;

        if (entryType == RosterEntryType.WorkingShift)
        {
            if (string.IsNullOrWhiteSpace(command.ShiftDefinitionRefId))
            {
                throw new CustomException(
                    "ShiftDefinitionRefId is required when EntryType is WORKING_SHIFT.",
                    [],
                    HttpStatusCode.BadRequest);
            }

            string shiftRefId = command.ShiftDefinitionRefId.Trim();
            shiftDefinitionId = await dbContext.ShiftDefinitions
                .AsNoTracking()
                .Where(x => x.ReferenceId == shiftRefId)
                .Select(x => (Guid?)x.Id)
                .FirstOrDefaultAsync(cancellationToken)
                .ConfigureAwait(false)
                ?? throw new NotFoundException($"Shift definition '{shiftRefId}' was not found.");
        }
        else if (!string.IsNullOrWhiteSpace(command.ShiftDefinitionRefId))
        {
            throw new CustomException(
                $"ShiftDefinitionRefId must be null when EntryType is {entryType.Key}.",
                [],
                HttpStatusCode.BadRequest);
        }

        var existing = await dbContext.ShiftRosterEntries
            .FirstOrDefaultAsync(
                x => x.EmployeeRefId == employeeRefId && x.WorkDate == command.WorkDate,
                cancellationToken)
            .ConfigureAwait(false);

        if (existing is not null)
        {
            existing.Update(entryType, shiftDefinitionId, command.Note);
            await dbContext.SaveChangesAsync(cancellationToken).ConfigureAwait(false);
            return existing.ReferenceId;
        }

        var entity = ShiftRosterEntry.Create(
            employeeRefId,
            command.WorkDate,
            entryType,
            shiftDefinitionId,
            command.Note);

        await dbContext.ShiftRosterEntries.AddAsync(entity, cancellationToken).ConfigureAwait(false);
        await dbContext.SaveChangesAsync(cancellationToken).ConfigureAwait(false);
        return entity.ReferenceId;
    }
}

public sealed class PublishShiftRosterEntryCommandValidator : AbstractValidator<PublishShiftRosterEntryCommand>
{
    public PublishShiftRosterEntryCommandValidator() => RuleFor(x => x.RefId).NotEmpty();
}

public sealed class PublishShiftRosterEntryCommandHandler(TimeAttendanceDbContext dbContext)
    : ICommandHandler<PublishShiftRosterEntryCommand, Unit>
{
    public async ValueTask<Unit> Handle(PublishShiftRosterEntryCommand command, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(command);

        string refId = command.RefId.Trim();
        var entity = await dbContext.ShiftRosterEntries
            .FirstOrDefaultAsync(x => x.ReferenceId == refId, cancellationToken)
            .ConfigureAwait(false)
            ?? throw new NotFoundException($"Shift roster entry '{refId}' was not found.");

        entity.Publish();
        await dbContext.SaveChangesAsync(cancellationToken).ConfigureAwait(false);
        return Unit.Value;
    }
}

public sealed class BulkPublishRosterEntriesCommandValidator : AbstractValidator<BulkPublishRosterEntriesCommand>
{
    public BulkPublishRosterEntriesCommandValidator()
    {
        RuleFor(x => x.ToDate)
            .GreaterThanOrEqualTo(x => x.FromDate)
            .When(x => x.EntryRefIds is null || x.EntryRefIds.Count == 0)
            .WithMessage("ToDate must be greater than or equal to FromDate.");
    }
}

public sealed class BulkPublishRosterEntriesCommandHandler(TimeAttendanceDbContext dbContext)
    : ICommandHandler<BulkPublishRosterEntriesCommand, int>
{
    public async ValueTask<int> Handle(BulkPublishRosterEntriesCommand command, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(command);

        IQueryable<ShiftRosterEntry> q = dbContext.ShiftRosterEntries
            .Where(x => x.Status == RosterStatus.Draft);

        if (command.EntryRefIds is { Count: > 0 })
        {
            string[] refIds = command.EntryRefIds
                .Where(r => !string.IsNullOrWhiteSpace(r))
                .Select(r => r.Trim())
                .Distinct(StringComparer.Ordinal)
                .ToArray();

            q = q.Where(x => refIds.Contains(x.ReferenceId));
        }
        else
        {
            q = q.Where(x => x.WorkDate >= command.FromDate && x.WorkDate <= command.ToDate);

            if (!string.IsNullOrWhiteSpace(command.EmployeeRefId))
            {
                string employeeRefId = command.EmployeeRefId.Trim();
                q = q.Where(x => x.EmployeeRefId == employeeRefId);
            }
        }

        var entries = await q.ToListAsync(cancellationToken).ConfigureAwait(false);
        foreach (var entry in entries)
        {
            entry.Publish();
        }

        if (entries.Count > 0)
        {
            await dbContext.SaveChangesAsync(cancellationToken).ConfigureAwait(false);
        }

        return entries.Count;
    }
}

public sealed class DeleteShiftRosterEntryCommandValidator : AbstractValidator<DeleteShiftRosterEntryCommand>
{
    public DeleteShiftRosterEntryCommandValidator() => RuleFor(x => x.RefId).NotEmpty();
}

public sealed class DeleteShiftRosterEntryCommandHandler(TimeAttendanceDbContext dbContext)
    : ICommandHandler<DeleteShiftRosterEntryCommand, Unit>
{
    public async ValueTask<Unit> Handle(DeleteShiftRosterEntryCommand command, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(command);

        string refId = command.RefId.Trim();
        var entity = await dbContext.ShiftRosterEntries
            .FirstOrDefaultAsync(x => x.ReferenceId == refId, cancellationToken)
            .ConfigureAwait(false)
            ?? throw new NotFoundException($"Shift roster entry '{refId}' was not found.");

        entity.Delete(deletedBy: null);
        await dbContext.SaveChangesAsync(cancellationToken).ConfigureAwait(false);
        return Unit.Value;
    }
}

public sealed class GetEmployeeRosterRangeQueryHandler(TimeAttendanceDbContext dbContext)
    : IQueryHandler<GetEmployeeRosterRangeQuery, IReadOnlyList<ShiftRosterEntryDto>>
{
    public async ValueTask<IReadOnlyList<ShiftRosterEntryDto>> Handle(
        GetEmployeeRosterRangeQuery query,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(query);

        string employeeRefId = query.EmployeeRefId.Trim();
        IQueryable<ShiftRosterEntry> q = dbContext.ShiftRosterEntries
            .AsNoTracking()
            .Where(x => x.EmployeeRefId == employeeRefId && x.WorkDate >= query.FromDate && x.WorkDate <= query.ToDate);

        if (query.PublishedOnly == true)
        {
            q = q.Where(x => x.Status == RosterStatus.Published);
        }

        var entries = await q
            .OrderBy(x => x.WorkDate)
            .ToListAsync(cancellationToken)
            .ConfigureAwait(false);

        if (entries.Count == 0)
        {
            return [];
        }

        var shiftIds = entries
            .Where(x => x.ShiftDefinitionId.HasValue)
            .Select(x => x.ShiftDefinitionId!.Value)
            .Distinct()
            .ToArray();

        Dictionary<Guid, string> shiftRefById = shiftIds.Length == 0
            ? []
            : await dbContext.ShiftDefinitions
                .AsNoTracking()
                .Where(s => shiftIds.Contains(s.Id))
                .ToDictionaryAsync(s => s.Id, s => s.ReferenceId, cancellationToken)
                .ConfigureAwait(false);

        return entries
            .Select(x => new ShiftRosterEntryDto(
                x.ReferenceId,
                x.EmployeeRefId,
                x.WorkDate,
                x.EntryType.Key,
                x.ShiftDefinitionId.HasValue && shiftRefById.TryGetValue(x.ShiftDefinitionId.Value, out string? sRef)
                    ? sRef
                    : null,
                x.Status.Key,
                x.Note))
            .ToList();
    }
}

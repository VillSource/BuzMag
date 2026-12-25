using FSH.Framework.Core.Domain;
using Villsource.BuzMag.TimeAttendance.Contracts.Constants;
using Villsource.Tool.UniqueKey;

namespace Villsource.BuzMag.TimeAttendance.Domain.Roster;

public sealed partial class ShiftRosterEntry : BaseEntity<Guid>, IAuditableEntity, ISoftDeletable
{
    private ShiftRosterEntry() { }

    public string ReferenceId { get; } = VillsourceId.Key;
    public string EmployeeRefId { get; private set; } = default!;
    public DateOnly WorkDate { get; private set; }
    public RosterEntryType EntryType { get; private set; } = default!;
    public Guid? ShiftDefinitionId { get; private set; }
    public RosterStatus Status { get; private set; } = RosterStatus.Draft;
    public string? Note { get; private set; }

    public static ShiftRosterEntry Create(
        string employeeRefId,
        DateOnly workDate,
        RosterEntryType entryType,
        Guid? shiftDefinitionId = null,
        string? note = null,
        RosterStatus? status = null)
    {
        ArgumentNullException.ThrowIfNull(entryType);
        ValidateShiftRule(entryType, shiftDefinitionId);

        return new ShiftRosterEntry
        {
            Id = Guid.CreateVersion7(),
            EmployeeRefId = TimeAttendanceRules.NormalizeRequiredText(employeeRefId, nameof(employeeRefId), TimeAttendanceRules.MaxRefIdLength),
            WorkDate = workDate,
            EntryType = entryType,
            ShiftDefinitionId = shiftDefinitionId,
            Status = status ?? RosterStatus.Draft,
            Note = TimeAttendanceRules.NormalizeOptionalText(note, TimeAttendanceRules.MaxNoteLength, nameof(note))
        };
    }

    public void Update(
        RosterEntryType entryType,
        Guid? shiftDefinitionId,
        string? note)
    {
        ArgumentNullException.ThrowIfNull(entryType);
        ValidateShiftRule(entryType, shiftDefinitionId);

        EntryType = entryType;
        ShiftDefinitionId = shiftDefinitionId;
        Note = TimeAttendanceRules.NormalizeOptionalText(note, TimeAttendanceRules.MaxNoteLength, nameof(note));
    }

    public void Publish() => Status = RosterStatus.Published;

    public void Unpublish() => Status = RosterStatus.Draft;

    public void Delete(string? deletedBy)
    {
        if (IsDeleted)
        {
            return;
        }

        IsDeleted = true;
        DeletedBy = deletedBy;
        DeletedOnUtc = DateTimeOffset.UtcNow;
    }

    private static void ValidateShiftRule(RosterEntryType entryType, Guid? shiftDefinitionId)
    {
        if (entryType == RosterEntryType.WorkingShift)
        {
            if (shiftDefinitionId is null || shiftDefinitionId == Guid.Empty)
            {
                throw new ArgumentException("ShiftDefinitionId is required when EntryType is WORKING_SHIFT.", nameof(shiftDefinitionId));
            }
        }
        else if (shiftDefinitionId is not null)
        {
            throw new ArgumentException($"ShiftDefinitionId must be null when EntryType is {entryType.Key}.", nameof(shiftDefinitionId));
        }
    }
}

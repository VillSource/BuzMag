using FSH.Framework.Core.Domain;
using Villsource.Tool.UniqueKey;

namespace Villsource.BuzMag.TimeAttendance.Domain.Schedules;

public sealed partial class WorkSchedulePatternDay : BaseEntity<Guid>, IAuditableEntity, ISoftDeletable
{
    private WorkSchedulePatternDay() { }

    public string ReferenceId { get; } = VillsourceId.Key;
    public Guid WorkScheduleTemplateId { get; private set; }
    public int DayIndex { get; private set; }
    public bool IsWeeklyOff { get; private set; }
    public Guid? ShiftDefinitionId { get; private set; }

    internal static WorkSchedulePatternDay Create(
        Guid workScheduleTemplateId,
        int dayIndex,
        bool isWeeklyOff,
        Guid? shiftDefinitionId)
    {
        ValidateShiftRule(isWeeklyOff, shiftDefinitionId);

        return new WorkSchedulePatternDay
        {
            Id = Guid.CreateVersion7(),
            WorkScheduleTemplateId = workScheduleTemplateId,
            DayIndex = dayIndex,
            IsWeeklyOff = isWeeklyOff,
            ShiftDefinitionId = shiftDefinitionId
        };
    }

    internal void Update(bool isWeeklyOff, Guid? shiftDefinitionId)
    {
        ValidateShiftRule(isWeeklyOff, shiftDefinitionId);
        IsWeeklyOff = isWeeklyOff;
        ShiftDefinitionId = shiftDefinitionId;
    }

    internal void Delete(string? deletedBy)
    {
        if (IsDeleted)
        {
            return;
        }

        IsDeleted = true;
        DeletedBy = deletedBy;
        DeletedOnUtc = DateTimeOffset.UtcNow;
    }

    private static void ValidateShiftRule(bool isWeeklyOff, Guid? shiftDefinitionId)
    {
        if (isWeeklyOff && shiftDefinitionId is not null)
        {
            throw new ArgumentException("ShiftDefinitionId must be null when IsWeeklyOff is true.", nameof(shiftDefinitionId));
        }

        if (!isWeeklyOff && (shiftDefinitionId is null || shiftDefinitionId == Guid.Empty))
        {
            throw new ArgumentException("ShiftDefinitionId is required when IsWeeklyOff is false.", nameof(shiftDefinitionId));
        }
    }
}

using FSH.Framework.Core.Domain;
using Villsource.BuzMag.TimeAttendance.Contracts.Constants;
using Villsource.Tool.UniqueKey;

namespace Villsource.BuzMag.TimeAttendance.Domain.Schedules;

public sealed partial class WorkScheduleTemplate : BaseEntity<Guid>, IAuditableEntity, ISoftDeletable
{
    private readonly List<WorkSchedulePatternDay> _patternDays = [];

    private WorkScheduleTemplate() { }

    public string ReferenceId { get; } = VillsourceId.Key;
    public string Code { get; private set; } = default!;
    public string Name { get; private set; } = default!;
    public ScheduleMode ScheduleMode { get; private set; } = default!;
    public HolidayBehavior HolidayBehavior { get; private set; } = default!;
    public int? CycleLengthDays { get; private set; }
    public bool IsActive { get; private set; } = true;

    public IReadOnlyCollection<WorkSchedulePatternDay> PatternDays => _patternDays.AsReadOnly();

    public static WorkScheduleTemplate Create(
        string code,
        string name,
        ScheduleMode scheduleMode,
        HolidayBehavior holidayBehavior,
        int? cycleLengthDays = null)
    {
        ArgumentNullException.ThrowIfNull(scheduleMode);
        ArgumentNullException.ThrowIfNull(holidayBehavior);
        ValidateCycleLength(scheduleMode, cycleLengthDays);

        return new WorkScheduleTemplate
        {
            Id = Guid.CreateVersion7(),
            Code = TimeAttendanceRules.NormalizeCode(code, nameof(code)),
            Name = TimeAttendanceRules.NormalizeRequiredText(name, nameof(name), TimeAttendanceRules.MaxNameLength),
            ScheduleMode = scheduleMode,
            HolidayBehavior = holidayBehavior,
            CycleLengthDays = scheduleMode == ScheduleMode.RotatingCycle ? cycleLengthDays : null,
            IsActive = true
        };
    }

    public void Update(
        string name,
        ScheduleMode scheduleMode,
        HolidayBehavior holidayBehavior,
        int? cycleLengthDays,
        string? deletedBy = null)
    {
        ArgumentNullException.ThrowIfNull(scheduleMode);
        ArgumentNullException.ThrowIfNull(holidayBehavior);
        ValidateCycleLength(scheduleMode, cycleLengthDays);

        var previousMode = ScheduleMode;
        Name = TimeAttendanceRules.NormalizeRequiredText(name, nameof(name), TimeAttendanceRules.MaxNameLength);
        ScheduleMode = scheduleMode;
        HolidayBehavior = holidayBehavior;
        CycleLengthDays = scheduleMode == ScheduleMode.RotatingCycle ? cycleLengthDays : null;

        if (scheduleMode == ScheduleMode.RosterOnly || previousMode != scheduleMode)
        {
            foreach (var existing in _patternDays.Where(d => !d.IsDeleted))
            {
                existing.Delete(deletedBy);
            }
        }
        else if (scheduleMode == ScheduleMode.RotatingCycle && CycleLengthDays.HasValue)
        {
            int maxDayIndex = CycleLengthDays.Value;
            foreach (var existing in _patternDays.Where(d => !d.IsDeleted && (d.DayIndex < 1 || d.DayIndex > maxDayIndex)))
            {
                existing.Delete(deletedBy);
            }
        }
    }

    public void SetPatternDays(
        IReadOnlyCollection<(int DayIndex, bool IsWeeklyOff, Guid? ShiftDefinitionId)> days,
        string? deletedBy = null)
    {
        ArgumentNullException.ThrowIfNull(days);

        if (ScheduleMode == ScheduleMode.RosterOnly && days.Count > 0)
        {
            throw new ArgumentException("ROSTER_ONLY schedule templates must not have pattern days.", nameof(days));
        }

        var seenDayIndices = new HashSet<int>();
        foreach (int dayIndex in days.Select(day => day.DayIndex))
        {
            if (!seenDayIndices.Add(dayIndex))
            {
                throw new ArgumentException($"Duplicate DayIndex {dayIndex} in schedule pattern.", nameof(days));
            }

            if (ScheduleMode == ScheduleMode.FixedWeekly && dayIndex is < 0 or > 6)
            {
                throw new ArgumentOutOfRangeException(nameof(days), $"FIXED_WEEKLY DayIndex must be in range 0..6, got {dayIndex}.");
            }

            if (ScheduleMode == ScheduleMode.RotatingCycle &&
                (CycleLengthDays is null || dayIndex < 1 || dayIndex > CycleLengthDays.Value))
            {
                throw new ArgumentOutOfRangeException(nameof(days), $"ROTATING_CYCLE DayIndex must be in range 1..{CycleLengthDays}, got {dayIndex}.");
            }
        }

        var activeByDayIndex = _patternDays
            .Where(d => !d.IsDeleted)
            .ToDictionary(d => d.DayIndex);

        foreach (var existing in activeByDayIndex.Values.Where(d => !seenDayIndices.Contains(d.DayIndex)))
        {
            existing.Delete(deletedBy);
        }

        foreach (var day in days)
        {
            if (activeByDayIndex.TryGetValue(day.DayIndex, out var existing))
            {
                existing.Update(day.IsWeeklyOff, day.ShiftDefinitionId);
            }
            else
            {
                _patternDays.Add(WorkSchedulePatternDay.Create(Id, day.DayIndex, day.IsWeeklyOff, day.ShiftDefinitionId));
            }
        }
    }

    public void Activate() => IsActive = true;

    public void Deactivate() => IsActive = false;

    public void Delete(string? deletedBy)
    {
        if (IsDeleted)
        {
            return;
        }

        IsDeleted = true;
        IsActive = false;
        DeletedBy = deletedBy;
        DeletedOnUtc = DateTimeOffset.UtcNow;
    }

    private static void ValidateCycleLength(ScheduleMode scheduleMode, int? cycleLengthDays)
    {
        if (scheduleMode == ScheduleMode.RotatingCycle)
        {
            if (cycleLengthDays is null || cycleLengthDays.Value < 1)
            {
                throw new ArgumentException("CycleLengthDays must be at least 1 when ScheduleMode is ROTATING_CYCLE.", nameof(cycleLengthDays));
            }
        }
        else if (cycleLengthDays is not null)
        {
            throw new ArgumentException($"CycleLengthDays must be null when ScheduleMode is {scheduleMode.Key}.", nameof(cycleLengthDays));
        }
    }
}

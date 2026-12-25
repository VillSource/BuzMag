using FSH.Framework.Core.Domain;
using Villsource.Tool.UniqueKey;

namespace Villsource.BuzMag.TimeAttendance.Domain.Shifts;

public sealed partial class ShiftDefinition : BaseEntity<Guid>, IAuditableEntity, ISoftDeletable
{
    private ShiftDefinition() { }

    public string ReferenceId { get; } = VillsourceId.Key;
    public string Code { get; private set; } = default!;
    public string Name { get; private set; } = default!;
    public TimeOnly StartTime { get; private set; }
    public TimeOnly EndTime { get; private set; }
    public int BreakMinutes { get; private set; }
    public int ExpectedWorkMinutes { get; private set; }

    /// <summary>
    /// When true, the shift crosses midnight and anchors to its start WorkDate.
    /// </summary>
    public bool CrossesMidnight { get; private set; }
    public TimeOnly? FirstHalfEndTime { get; private set; }
    public TimeOnly? SecondHalfStartTime { get; private set; }
    public string? ColorHex { get; private set; }
    public bool IsActive { get; private set; } = true;

    public static ShiftDefinition Create(
        string code,
        string name,
        TimeOnly startTime,
        TimeOnly endTime,
        int breakMinutes,
        int expectedWorkMinutes,
        bool crossesMidnight,
        TimeOnly? firstHalfEndTime = null,
        TimeOnly? secondHalfStartTime = null,
        string? colorHex = null)
    {
        ValidateTiming(startTime, endTime, crossesMidnight, breakMinutes, expectedWorkMinutes);

        return new ShiftDefinition
        {
            Id = Guid.CreateVersion7(),
            Code = TimeAttendanceRules.NormalizeCode(code, nameof(code)),
            Name = TimeAttendanceRules.NormalizeRequiredText(name, nameof(name), TimeAttendanceRules.MaxNameLength),
            StartTime = startTime,
            EndTime = endTime,
            BreakMinutes = breakMinutes,
            ExpectedWorkMinutes = expectedWorkMinutes,
            CrossesMidnight = crossesMidnight,
            FirstHalfEndTime = firstHalfEndTime,
            SecondHalfStartTime = secondHalfStartTime,
            ColorHex = TimeAttendanceRules.NormalizeOptionalText(colorHex, TimeAttendanceRules.MaxColorHexLength, nameof(colorHex)),
            IsActive = true
        };
    }

    public void Update(
        string name,
        TimeOnly startTime,
        TimeOnly endTime,
        int breakMinutes,
        int expectedWorkMinutes,
        bool crossesMidnight,
        TimeOnly? firstHalfEndTime,
        TimeOnly? secondHalfStartTime,
        string? colorHex)
    {
        ValidateTiming(startTime, endTime, crossesMidnight, breakMinutes, expectedWorkMinutes);

        Name = TimeAttendanceRules.NormalizeRequiredText(name, nameof(name), TimeAttendanceRules.MaxNameLength);
        StartTime = startTime;
        EndTime = endTime;
        BreakMinutes = breakMinutes;
        ExpectedWorkMinutes = expectedWorkMinutes;
        CrossesMidnight = crossesMidnight;
        FirstHalfEndTime = firstHalfEndTime;
        SecondHalfStartTime = secondHalfStartTime;
        ColorHex = TimeAttendanceRules.NormalizeOptionalText(colorHex, TimeAttendanceRules.MaxColorHexLength, nameof(colorHex));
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

    private static void ValidateTiming(
        TimeOnly startTime,
        TimeOnly endTime,
        bool crossesMidnight,
        int breakMinutes,
        int expectedWorkMinutes)
    {
        if (!crossesMidnight && endTime <= startTime)
        {
            throw new ArgumentException("EndTime must be after StartTime when CrossesMidnight is false.", nameof(endTime));
        }

        if (crossesMidnight && endTime > startTime)
        {
            throw new ArgumentException("EndTime must be on or before StartTime when CrossesMidnight is true.", nameof(endTime));
        }

        if (breakMinutes < 0)
        {
            throw new ArgumentOutOfRangeException(nameof(breakMinutes), "BreakMinutes must be zero or greater.");
        }

        if (expectedWorkMinutes <= 0)
        {
            throw new ArgumentOutOfRangeException(nameof(expectedWorkMinutes), "ExpectedWorkMinutes must be greater than zero.");
        }
    }
}

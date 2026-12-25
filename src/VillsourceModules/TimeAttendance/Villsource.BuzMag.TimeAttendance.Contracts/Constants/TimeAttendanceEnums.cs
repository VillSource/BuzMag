using Thinktecture;

namespace Villsource.BuzMag.TimeAttendance.Contracts.Constants;

[SmartEnum<string>]
public sealed partial class ScheduleMode
{
    public static readonly ScheduleMode FixedWeekly = new("FIXED_WEEKLY", "Fixed Weekly", "Fixed repeating 7-day weekly schedule (DayIndex 0..6, Sunday..Saturday).", 1);
    public static readonly ScheduleMode RotatingCycle = new("ROTATING_CYCLE", "Rotating Cycle", "Repeating N-day cycle anchored to a CycleAnchorDate (DayIndex 1..CycleLengthDays).", 2);
    public static readonly ScheduleMode RosterOnly = new("ROSTER_ONLY", "Roster Only", "No default pattern; schedules come exclusively from explicit shift roster entries.", 3);

    private static readonly Lazy<string> AllowedKeysCache = new(() => string.Join(", ", Items.Select(i => i.Key)));

    public string DisplayName { get; }
    public string Description { get; }
    public int SortOrder { get; }

    public static string AllowedKeysDescription => AllowedKeysCache.Value;

    public static ScheduleMode FromKey(string key)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(key);
        if (!SmartEnumLookupHelper.TryNormalizeKey(key, out var normalized) || !TryGet(normalized, out var result))
        {
            throw new ArgumentException($"Invalid schedule mode '{key}'. Allowed values: {AllowedKeysDescription}.", nameof(key));
        }

        return result;
    }

    public static bool IsValidKey(string? key) =>
        SmartEnumLookupHelper.TryNormalizeKey(key, out var normalized) && TryGet(normalized, out _);
}

[SmartEnum<string>]
public sealed partial class HolidayBehavior
{
    public static readonly HolidayBehavior AutoOff = new("AUTO_OFF", "Auto Off", "Public holidays automatically turn scheduled working days into holiday off days.", 1);
    public static readonly HolidayBehavior WorkAsScheduled = new("WORK_AS_SCHEDULED", "Work As Scheduled", "Employees remain scheduled to work on public holidays unless overridden by roster.", 2);
    public static readonly HolidayBehavior HalfDay = new("HALF_DAY", "Half Day", "Public holidays reduce scheduled working days to a half day.", 3);

    private static readonly Lazy<string> AllowedKeysCache = new(() => string.Join(", ", Items.Select(i => i.Key)));

    public string DisplayName { get; }
    public string Description { get; }
    public int SortOrder { get; }

    public static string AllowedKeysDescription => AllowedKeysCache.Value;

    public static HolidayBehavior FromKey(string key)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(key);
        if (!SmartEnumLookupHelper.TryNormalizeKey(key, out var normalized) || !TryGet(normalized, out var result))
        {
            throw new ArgumentException($"Invalid holiday behavior '{key}'. Allowed values: {AllowedKeysDescription}.", nameof(key));
        }

        return result;
    }

    public static bool IsValidKey(string? key) =>
        SmartEnumLookupHelper.TryNormalizeKey(key, out var normalized) && TryGet(normalized, out _);
}

[SmartEnum<string>]
public sealed partial class RosterEntryType
{
    public static readonly RosterEntryType WorkingShift = new("WORKING_SHIFT", "Working Shift", "Employee is rostered to work the specified shift definition.", 1);
    public static readonly RosterEntryType WeeklyOff = new("WEEKLY_OFF", "Weekly Off", "Employee is rostered off for a weekly rest day.", 2);
    public static readonly RosterEntryType HolidayOff = new("HOLIDAY_OFF", "Holiday Off", "Employee is rostered off for a public holiday.", 3);

    private static readonly Lazy<string> AllowedKeysCache = new(() => string.Join(", ", Items.Select(i => i.Key)));

    public string DisplayName { get; }
    public string Description { get; }
    public int SortOrder { get; }

    public static string AllowedKeysDescription => AllowedKeysCache.Value;

    public static RosterEntryType FromKey(string key)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(key);
        if (!SmartEnumLookupHelper.TryNormalizeKey(key, out var normalized) || !TryGet(normalized, out var result))
        {
            throw new ArgumentException($"Invalid roster entry type '{key}'. Allowed values: {AllowedKeysDescription}.", nameof(key));
        }

        return result;
    }

    public static bool IsValidKey(string? key) =>
        SmartEnumLookupHelper.TryNormalizeKey(key, out var normalized) && TryGet(normalized, out _);
}

[SmartEnum<string>]
public sealed partial class RosterStatus
{
    public static readonly RosterStatus Draft = new("DRAFT", "Draft", "Draft roster entry not yet published or active for schedule resolution.", 1);
    public static readonly RosterStatus Published = new("PUBLISHED", "Published", "Published roster entry active for schedule resolution.", 2);

    private static readonly Lazy<string> AllowedKeysCache = new(() => string.Join(", ", Items.Select(i => i.Key)));

    public string DisplayName { get; }
    public string Description { get; }
    public int SortOrder { get; }

    public static string AllowedKeysDescription => AllowedKeysCache.Value;

    public static RosterStatus FromKey(string key)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(key);
        if (!SmartEnumLookupHelper.TryNormalizeKey(key, out var normalized) || !TryGet(normalized, out var result))
        {
            throw new ArgumentException($"Invalid roster status '{key}'. Allowed values: {AllowedKeysDescription}.", nameof(key));
        }

        return result;
    }

    public static bool IsValidKey(string? key) =>
        SmartEnumLookupHelper.TryNormalizeKey(key, out var normalized) && TryGet(normalized, out _);
}

[SmartEnum<string>]
public sealed partial class EffectiveDayType
{
    public static readonly EffectiveDayType WorkingDay = new("WORKING_DAY", "Working Day", "Regular scheduled working day.", 1);
    public static readonly EffectiveDayType WeeklyOff = new("WEEKLY_OFF", "Weekly Off", "Regular weekly rest day.", 2);
    public static readonly EffectiveDayType PublicHolidayOff = new("PUBLIC_HOLIDAY_OFF", "Public Holiday Off", "Off day due to a public holiday.", 3);
    public static readonly EffectiveDayType HolidayWorkingDay = new("HOLIDAY_WORKING_DAY", "Holiday Working Day", "Scheduled working day falling on a public holiday.", 4);
    public static readonly EffectiveDayType Unscheduled = new("UNSCHEDULED", "Unscheduled", "No roster entry or schedule pattern applies to this date.", 5);

    private static readonly Lazy<string> AllowedKeysCache = new(() => string.Join(", ", Items.Select(i => i.Key)));

    public string DisplayName { get; }
    public string Description { get; }
    public int SortOrder { get; }

    public static string AllowedKeysDescription => AllowedKeysCache.Value;

    public static EffectiveDayType FromKey(string key)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(key);
        if (!SmartEnumLookupHelper.TryNormalizeKey(key, out var normalized) || !TryGet(normalized, out var result))
        {
            throw new ArgumentException($"Invalid effective day type '{key}'. Allowed values: {AllowedKeysDescription}.", nameof(key));
        }

        return result;
    }

    public static bool IsValidKey(string? key) =>
        SmartEnumLookupHelper.TryNormalizeKey(key, out var normalized) && TryGet(normalized, out _);
}

[SmartEnum<string>]
public sealed partial class ScheduleResolutionSource
{
    public static readonly ScheduleResolutionSource Roster = new("ROSTER", "Roster", "Resolved from a published shift roster entry.", 1);
    public static readonly ScheduleResolutionSource HolidayRule = new("HOLIDAY_RULE", "Holiday Rule", "Resolved by applying the schedule template's holiday behavior rule.", 2);
    public static readonly ScheduleResolutionSource SchedulePattern = new("SCHEDULE_PATTERN", "Schedule Pattern", "Resolved from the assigned work schedule template pattern.", 3);
    public static readonly ScheduleResolutionSource None = new("NONE", "None", "No schedule assignment or roster entry found for the date.", 4);

    private static readonly Lazy<string> AllowedKeysCache = new(() => string.Join(", ", Items.Select(i => i.Key)));

    public string DisplayName { get; }
    public string Description { get; }
    public int SortOrder { get; }

    public static string AllowedKeysDescription => AllowedKeysCache.Value;

    public static ScheduleResolutionSource FromKey(string key)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(key);
        if (!SmartEnumLookupHelper.TryNormalizeKey(key, out var normalized) || !TryGet(normalized, out var result))
        {
            throw new ArgumentException($"Invalid schedule resolution source '{key}'. Allowed values: {AllowedKeysDescription}.", nameof(key));
        }

        return result;
    }

    public static bool IsValidKey(string? key) =>
        SmartEnumLookupHelper.TryNormalizeKey(key, out var normalized) && TryGet(normalized, out _);
}

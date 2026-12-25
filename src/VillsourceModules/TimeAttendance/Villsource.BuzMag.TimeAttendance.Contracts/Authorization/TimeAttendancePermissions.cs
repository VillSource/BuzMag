using FSH.Framework.Shared.Constants;

namespace Villsource.BuzMag.TimeAttendance.Contracts.Authorization;

public static class TimeAttendancePermissions
{
    public static class Shifts
    {
        public const string Resource = "TimeAttendance.Shift";
        public const string View = $"Permissions.{Resource}.View";
        public const string Create = $"Permissions.{Resource}.Create";
        public const string Update = $"Permissions.{Resource}.Update";
        public const string Delete = $"Permissions.{Resource}.Delete";
    }

    public static class ScheduleTemplates
    {
        public const string Resource = "TimeAttendance.ScheduleTemplate";
        public const string View = $"Permissions.{Resource}.View";
        public const string Create = $"Permissions.{Resource}.Create";
        public const string Update = $"Permissions.{Resource}.Update";
        public const string Delete = $"Permissions.{Resource}.Delete";
    }

    public static class Assignments
    {
        public const string Resource = "TimeAttendance.Assignment";
        public const string View = $"Permissions.{Resource}.View";
        public const string Create = $"Permissions.{Resource}.Create";
        public const string Update = $"Permissions.{Resource}.Update";
        public const string Delete = $"Permissions.{Resource}.Delete";
    }

    public static class Roster
    {
        public const string Resource = "TimeAttendance.Roster";
        public const string View = $"Permissions.{Resource}.View";
        public const string Create = $"Permissions.{Resource}.Create";
        public const string Update = $"Permissions.{Resource}.Update";
        public const string Publish = $"Permissions.{Resource}.Publish";
        public const string Delete = $"Permissions.{Resource}.Delete";
    }

    public static class Schedules
    {
        public const string Resource = "TimeAttendance.Schedule";
        public const string View = $"Permissions.{Resource}.View";
    }

    public static IReadOnlyList<FshPermission> All { get; } =
    [
        new("View Shift Definitions", ActionConstants.View, Shifts.Resource, IsBasic: true),
        new("Create Shift Definition", ActionConstants.Create, Shifts.Resource, IsBasic: false),
        new("Update Shift Definition", ActionConstants.Update, Shifts.Resource, IsBasic: false),
        new("Delete Shift Definition", ActionConstants.Delete, Shifts.Resource, IsBasic: false),

        new("View Work Schedule Templates", ActionConstants.View, ScheduleTemplates.Resource, IsBasic: true),
        new("Create Work Schedule Template", ActionConstants.Create, ScheduleTemplates.Resource, IsBasic: false),
        new("Update Work Schedule Template", ActionConstants.Update, ScheduleTemplates.Resource, IsBasic: false),
        new("Delete Work Schedule Template", ActionConstants.Delete, ScheduleTemplates.Resource, IsBasic: false),

        new("View Employee Schedule Assignments", ActionConstants.View, Assignments.Resource, IsBasic: true),
        new("Create Employee Schedule Assignment", ActionConstants.Create, Assignments.Resource, IsBasic: false),
        new("Update Employee Schedule Assignment", ActionConstants.Update, Assignments.Resource, IsBasic: false),
        new("Delete Employee Schedule Assignment", ActionConstants.Delete, Assignments.Resource, IsBasic: false),

        new("View Shift Roster Entries", ActionConstants.View, Roster.Resource, IsBasic: true),
        new("Create Shift Roster Entry", ActionConstants.Create, Roster.Resource, IsBasic: false),
        new("Update Shift Roster Entry", ActionConstants.Update, Roster.Resource, IsBasic: false),
        new("Publish Shift Roster Entries", "Publish", Roster.Resource, IsBasic: false),
        new("Delete Shift Roster Entry", ActionConstants.Delete, Roster.Resource, IsBasic: false),

        new("View Resolved Employee Schedules", ActionConstants.View, Schedules.Resource, IsBasic: true),
    ];
}

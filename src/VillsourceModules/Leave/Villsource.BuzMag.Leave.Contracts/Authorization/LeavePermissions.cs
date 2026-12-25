using FSH.Framework.Shared.Constants;

namespace Villsource.BuzMag.Leave.Contracts.Authorization;

public static class LeavePermissions
{
    public static class LeaveTypes
    {
        public const string Resource = "Leave.LeaveType";
        public const string View = $"Permissions.{Resource}.View";
        public const string Create = $"Permissions.{Resource}.Create";
        public const string Update = $"Permissions.{Resource}.Update";
        public const string Delete = $"Permissions.{Resource}.Delete";
    }

    public static class LeavePolicies
    {
        public const string Resource = "Leave.LeavePolicy";
        public const string View = $"Permissions.{Resource}.View";
        public const string Create = $"Permissions.{Resource}.Create";
        public const string Update = $"Permissions.{Resource}.Update";
        public const string Delete = $"Permissions.{Resource}.Delete";
    }

    public static class LeaveBalances
    {
        public const string Resource = "Leave.LeaveBalance";
        public const string View = $"Permissions.{Resource}.View";
        public const string Accrue = $"Permissions.{Resource}.Accrue";
        public const string Adjust = $"Permissions.{Resource}.Adjust";
    }

    public static class WorkflowBindings
    {
        public const string Resource = "Leave.WorkflowBinding";
        public const string View = $"Permissions.{Resource}.View";
        public const string Create = $"Permissions.{Resource}.Create";
        public const string Update = $"Permissions.{Resource}.Update";
        public const string Delete = $"Permissions.{Resource}.Delete";
    }

    public static class Requests
    {
        public const string Resource = "Leave.Request";
        public const string View = $"Permissions.{Resource}.View";
        public const string Create = $"Permissions.{Resource}.Create";
        public const string Update = $"Permissions.{Resource}.Update";
        public const string Submit = $"Permissions.{Resource}.Submit";
        public const string Cancel = $"Permissions.{Resource}.Cancel";
        public const string Callback = $"Permissions.{Resource}.Callback";
    }

    public static IReadOnlyList<FshPermission> All { get; } =
    [
        new("View Leave Types", ActionConstants.View, LeaveTypes.Resource, IsBasic: true),
        new("Create Leave Type", ActionConstants.Create, LeaveTypes.Resource, IsBasic: false),
        new("Update Leave Type", ActionConstants.Update, LeaveTypes.Resource, IsBasic: false),
        new("Delete Leave Type", ActionConstants.Delete, LeaveTypes.Resource, IsBasic: false),

        new("View Leave Policies", ActionConstants.View, LeavePolicies.Resource, IsBasic: true),
        new("Create Leave Policy", ActionConstants.Create, LeavePolicies.Resource, IsBasic: false),
        new("Update Leave Policy", ActionConstants.Update, LeavePolicies.Resource, IsBasic: false),
        new("Delete Leave Policy", ActionConstants.Delete, LeavePolicies.Resource, IsBasic: false),

        new("View Leave Balances", ActionConstants.View, LeaveBalances.Resource, IsBasic: true),
        new("Accrue Leave Balances", "Accrue", LeaveBalances.Resource, IsBasic: false),
        new("Adjust Leave Balances", "Adjust", LeaveBalances.Resource, IsBasic: false),

        new("View Leave Workflow Bindings", ActionConstants.View, WorkflowBindings.Resource, IsBasic: true),
        new("Create Leave Workflow Binding", ActionConstants.Create, WorkflowBindings.Resource, IsBasic: false),
        new("Update Leave Workflow Binding", ActionConstants.Update, WorkflowBindings.Resource, IsBasic: false),
        new("Delete Leave Workflow Binding", ActionConstants.Delete, WorkflowBindings.Resource, IsBasic: false),

        new("View Leave Requests", ActionConstants.View, Requests.Resource, IsBasic: true),
        new("Create Leave Request Draft", ActionConstants.Create, Requests.Resource, IsBasic: true),
        new("Update Leave Request Draft", ActionConstants.Update, Requests.Resource, IsBasic: true),
        new("Submit Leave Request", "Submit", Requests.Resource, IsBasic: true),
        new("Cancel Leave Request", "Cancel", Requests.Resource, IsBasic: true),
        new("Leave Workflow Callback", "Callback", Requests.Resource, IsBasic: false),
    ];
}

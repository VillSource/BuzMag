using FSH.Framework.Shared.Constants;

namespace Villsource.FSH.Modules.People.Contracts.Authorization;

/// <summary>
/// Permission constants for the Core ERP People module.
/// Separates general workforce directory visibility from PDPA/sensitive personal profile access.
/// </summary>
public static class PeoplePermissions
{
    public static class Persons
    {
        public const string Resource = "People.Person";
        public const string View = $"Permissions.{Resource}.View";
        public const string Create = $"Permissions.{Resource}.Create";
        public const string Update = $"Permissions.{Resource}.Update";
        public const string Activate = $"Permissions.{Resource}.Activate";
        public const string BindUser = $"Permissions.{Resource}.BindUser";
        public const string Delete = $"Permissions.{Resource}.Delete";
    }

    public static class SensitiveProfile
    {
        public const string Resource = "People.SensitiveProfile";
        public const string View = $"Permissions.{Resource}.View";
        public const string Manage = $"Permissions.{Resource}.Manage";
    }

    public static class WorkRelationships
    {
        public const string Resource = "People.WorkRelationship";
        public const string View = $"Permissions.{Resource}.View";
        public const string Hire = $"Permissions.{Resource}.Hire";
        public const string Update = $"Permissions.{Resource}.Update";
        public const string TransitionStatus = $"Permissions.{Resource}.TransitionStatus";
        public const string Terminate = $"Permissions.{Resource}.Terminate";
    }

    public static class PositionAssignments
    {
        public const string Resource = "People.PositionAssignment";
        public const string View = $"Permissions.{Resource}.View";
        public const string Assign = $"Permissions.{Resource}.Assign";
        public const string Update = $"Permissions.{Resource}.Update";
        public const string End = $"Permissions.{Resource}.End";
    }

    public static class CostAllocations
    {
        public const string Resource = "People.CostAllocation";
        public const string View = $"Permissions.{Resource}.View";
        public const string Manage = $"Permissions.{Resource}.Manage";
    }

    public static class WorkforceTransactions
    {
        public const string Resource = "People.WorkforceTransaction";
        public const string View = $"Permissions.{Resource}.View";
        public const string CancelScheduled = $"Permissions.{Resource}.CancelScheduled";
    }

    public static IReadOnlyList<FshPermission> All { get; } =
    [
        new("View People Directory", ActionConstants.View, Persons.Resource, IsBasic: true),
        new("Create Person", ActionConstants.Create, Persons.Resource, IsBasic: false),
        new("Update Person Profile", ActionConstants.Update, Persons.Resource, IsBasic: false),
        new("Activate or Deactivate Person", "Activate", Persons.Resource, IsBasic: false),
        new("Bind Identity User to Person", "BindUser", Persons.Resource, IsBasic: false),
        new("Delete Person", ActionConstants.Delete, Persons.Resource, IsBasic: false),

        new("View Sensitive Personal Profile & IDs", ActionConstants.View, SensitiveProfile.Resource, IsBasic: false),
        new("Manage Sensitive Personal Profile & IDs", "Manage", SensitiveProfile.Resource, IsBasic: false),

        new("View Work Relationships", ActionConstants.View, WorkRelationships.Resource, IsBasic: true),
        new("Hire or Rehire Worker", "Hire", WorkRelationships.Resource, IsBasic: false),
        new("Update Work Relationship Terms", ActionConstants.Update, WorkRelationships.Resource, IsBasic: false),
        new("Transition Work Relationship Status", "TransitionStatus", WorkRelationships.Resource, IsBasic: false),
        new("Terminate Work Relationship", "Terminate", WorkRelationships.Resource, IsBasic: false),

        new("View Position Assignments", ActionConstants.View, PositionAssignments.Resource, IsBasic: true),
        new("Assign or Transfer Worker Position", "Assign", PositionAssignments.Resource, IsBasic: false),
        new("Update Position Assignment", ActionConstants.Update, PositionAssignments.Resource, IsBasic: false),
        new("End Position Assignment", "End", PositionAssignments.Resource, IsBasic: false),

        new("View Worker Cost Center Allocations", ActionConstants.View, CostAllocations.Resource, IsBasic: true),
        new("Manage Worker Cost Center Allocations", "Manage", CostAllocations.Resource, IsBasic: false),

        new("View Workforce Transaction History", ActionConstants.View, WorkforceTransactions.Resource, IsBasic: false),
        new("Cancel Scheduled Workforce Transactions", "CancelScheduled", WorkforceTransactions.Resource, IsBasic: false),
    ];
}

using FSH.Framework.Shared.Constants;

namespace Villsource.FSH.Modules.Employees.Contracts.Authorization;

/// <summary>
/// Permission constants for the Employees module following
/// <c>Permissions.{Resource}.{Action}</c>.
/// </summary>
public static class EmployeesPermissions
{
    public static class Employees
    {
        public const string Resource = "Employees.Employee";
        public const string View = $"Permissions.{Resource}.View";
        public const string ViewSensitive = $"Permissions.{Resource}.ViewSensitive";
        public const string Create = $"Permissions.{Resource}.Create";
        public const string Update = $"Permissions.{Resource}.Update";
        public const string Delete = $"Permissions.{Resource}.Delete";
        public const string ManageUserLink = $"Permissions.{Resource}.ManageUserLink";
        public const string Terminate = $"Permissions.{Resource}.Terminate";
    }

    public static class Employments
    {
        public const string Resource = "Employees.Employment";
        public const string View = $"Permissions.{Resource}.View";
        public const string Create = $"Permissions.{Resource}.Create";
        public const string Update = $"Permissions.{Resource}.Update";
        public const string End = $"Permissions.{Resource}.End";
        public const string Delete = $"Permissions.{Resource}.Delete";
    }

    public static class Contracts
    {
        public const string Resource = "Employees.Contract";
        public const string View = $"Permissions.{Resource}.View";
        public const string Create = $"Permissions.{Resource}.Create";
        public const string Update = $"Permissions.{Resource}.Update";
        public const string Terminate = $"Permissions.{Resource}.Terminate";
        public const string Delete = $"Permissions.{Resource}.Delete";
    }

    public static IReadOnlyList<FshPermission> All { get; } =
    [
        new("View Employee Directory", ActionConstants.View, Employees.Resource, IsBasic: true),
        new("View Sensitive Employee HR Details", "ViewSensitive", Employees.Resource, IsBasic: false),
        new("Create Employee", ActionConstants.Create, Employees.Resource, IsBasic: false),
        new("Update Employee", ActionConstants.Update, Employees.Resource, IsBasic: false),
        new("Delete Employee", ActionConstants.Delete, Employees.Resource, IsBasic: false),
        new("Manage Employee User Link", "ManageUserLink", Employees.Resource, IsBasic: false),
        new("Terminate Employee", "Terminate", Employees.Resource, IsBasic: false),

        new("View Employments", ActionConstants.View, Employments.Resource, IsBasic: true),
        new("Assign Employment", ActionConstants.Create, Employments.Resource, IsBasic: false),
        new("Update Employment", ActionConstants.Update, Employments.Resource, IsBasic: false),
        new("End Employment", "End", Employments.Resource, IsBasic: false),
        new("Delete Employment", ActionConstants.Delete, Employments.Resource, IsBasic: false),

        new("View Employment Contracts", ActionConstants.View, Contracts.Resource, IsBasic: false),
        new("Create Employment Contract", ActionConstants.Create, Contracts.Resource, IsBasic: false),
        new("Update Employment Contract", ActionConstants.Update, Contracts.Resource, IsBasic: false),
        new("Terminate Employment Contract", "Terminate", Contracts.Resource, IsBasic: false),
        new("Delete Employment Contract", ActionConstants.Delete, Contracts.Resource, IsBasic: false)
    ];
}

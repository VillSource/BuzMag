using FSH.Framework.Shared.Constants;

namespace Villsource.FSH.Modules.Organization.Contracts.Authorization;

/// <summary>
/// Permission constants for the Organization module. Permissions follow the
/// <c>Permissions.{Resource}.{Action}</c> shape per framework convention.
/// </summary>
public static class OrganizationPermissions
{
    public static class Units
    {
        public const string Resource = "Organization.Unit";
        public const string View = $"Permissions.{Resource}.View";
        public const string Create = $"Permissions.{Resource}.Create";
        public const string Update = $"Permissions.{Resource}.Update";
        public const string Delete = $"Permissions.{Resource}.Delete";
        public const string Move = $"Permissions.{Resource}.Move";
        public const string AssignPosition = $"Permissions.{Resource}.AssignPosition";
        public const string Activate = $"Permissions.{Resource}.Activate";
    }

    public static class UnitTypes
    {
        public const string Resource = "Organization.UnitType";
        public const string View = $"Permissions.{Resource}.View";
        public const string Create = $"Permissions.{Resource}.Create";
        public const string Update = $"Permissions.{Resource}.Update";
        public const string Activate = $"Permissions.{Resource}.Activate";
        public const string Delete = $"Permissions.{Resource}.Delete";
    }

    public static class LegalEntities
    {
        public const string Resource = "Organization.LegalEntity";
        public const string View = $"Permissions.{Resource}.View";
        public const string Create = $"Permissions.{Resource}.Create";
        public const string Update = $"Permissions.{Resource}.Update";
        public const string ManageBranches = $"Permissions.{Resource}.ManageBranches";
        public const string Delete = $"Permissions.{Resource}.Delete";
    }

    public static class CostCenters
    {
        public const string Resource = "Organization.CostCenter";
        public const string View = $"Permissions.{Resource}.View";
        public const string Create = $"Permissions.{Resource}.Create";
        public const string Update = $"Permissions.{Resource}.Update";
        public const string Activate = $"Permissions.{Resource}.Activate";
        public const string ManagePosting = $"Permissions.{Resource}.ManagePosting";
        public const string Delete = $"Permissions.{Resource}.Delete";
    }

    public static class JobGrades
    {
        public const string Resource = "Organization.JobGrade";
        public const string View = $"Permissions.{Resource}.View";
        public const string Create = $"Permissions.{Resource}.Create";
        public const string Update = $"Permissions.{Resource}.Update";
        public const string Activate = $"Permissions.{Resource}.Activate";
        public const string Delete = $"Permissions.{Resource}.Delete";
    }

    public static class JobFamilies
    {
        public const string Resource = "Organization.JobFamily";
        public const string View = $"Permissions.{Resource}.View";
        public const string Create = $"Permissions.{Resource}.Create";
        public const string Update = $"Permissions.{Resource}.Update";
        public const string Activate = $"Permissions.{Resource}.Activate";
        public const string Delete = $"Permissions.{Resource}.Delete";
    }

    public static class Jobs
    {
        public const string Resource = "Organization.Job";
        public const string View = $"Permissions.{Resource}.View";
        public const string Create = $"Permissions.{Resource}.Create";
        public const string Update = $"Permissions.{Resource}.Update";
        public const string Activate = $"Permissions.{Resource}.Activate";
        public const string Delete = $"Permissions.{Resource}.Delete";
    }

    public static class Positions
    {
        public const string Resource = "Organization.Position";
        public const string View = $"Permissions.{Resource}.View";
        public const string Create = $"Permissions.{Resource}.Create";
        public const string Update = $"Permissions.{Resource}.Update";
        public const string Activate = $"Permissions.{Resource}.Activate";
        public const string Delete = $"Permissions.{Resource}.Delete";
    }

    public static class PositionDelegations
    {
        public const string Resource = "Organization.PositionDelegation";
        public const string View = $"Permissions.{Resource}.View";
        public const string Create = $"Permissions.{Resource}.Create";
        public const string Update = $"Permissions.{Resource}.Update";
        public const string Revoke = $"Permissions.{Resource}.Revoke";
        public const string Delete = $"Permissions.{Resource}.Delete";
    }

    public static class DocumentTypes
    {
        public const string Resource = "Organization.DocumentType";
        public const string View = $"Permissions.{Resource}.View";
    }

    public static IReadOnlyList<FshPermission> All { get; } =
    [
        new("View Organization Unit", ActionConstants.View, Units.Resource, IsBasic: true),
        new("Create Organization Unit", ActionConstants.Create, Units.Resource, IsBasic: false),
        new("Update Organization Unit", ActionConstants.Update, Units.Resource, IsBasic: false),
        new("Delete Organization Unit", ActionConstants.Delete, Units.Resource, IsBasic: false),
        new("Move Organization Unit", "Move", Units.Resource, IsBasic: false),
        new("Assign Position to Organization Unit", "AssignPosition", Units.Resource, IsBasic: false),
        new("Activate Organization Unit", "Activate", Units.Resource, IsBasic: false),
        
        new("View Organization Unit Types", ActionConstants.View, UnitTypes.Resource, IsBasic: true),
        new("Create Organization Unit Types", ActionConstants.Create, UnitTypes.Resource, IsBasic: false),
        new("Update Organization Unit Types", ActionConstants.Update, UnitTypes.Resource, IsBasic: false),
        new("Activate Organization Unit Types", "Activate", UnitTypes.Resource, IsBasic: false),
        new("Delete Organization Unit Types", ActionConstants.Delete, UnitTypes.Resource, IsBasic: false),

        new("View Legal Entities", ActionConstants.View, LegalEntities.Resource, IsBasic: true),
        new("Create Legal Entities", ActionConstants.Create, LegalEntities.Resource, IsBasic: false),
        new("Update Legal Entities", ActionConstants.Update, LegalEntities.Resource, IsBasic: false),
        new("Manage Legal Entity Tax Branches", "ManageBranches", LegalEntities.Resource, IsBasic: false),
        new("Delete Legal Entities", ActionConstants.Delete, LegalEntities.Resource, IsBasic: false),

        new("View Cost Centers", ActionConstants.View, CostCenters.Resource, IsBasic: true),
        new("Create Cost Centers", ActionConstants.Create, CostCenters.Resource, IsBasic: false),
        new("Update Cost Centers", ActionConstants.Update, CostCenters.Resource, IsBasic: false),
        new("Activate Cost Centers", "Activate", CostCenters.Resource, IsBasic: false),
        new("Manage Cost Center Posting", "ManagePosting", CostCenters.Resource, IsBasic: false),
        new("Delete Cost Centers", ActionConstants.Delete, CostCenters.Resource, IsBasic: false),

        new("View Job Grades", ActionConstants.View, JobGrades.Resource, IsBasic: true),
        new("Create Job Grades", ActionConstants.Create, JobGrades.Resource, IsBasic: false),
        new("Update Job Grades", ActionConstants.Update, JobGrades.Resource, IsBasic: false),
        new("Activate Job Grades", "Activate", JobGrades.Resource, IsBasic: false),
        new("Delete Job Grades", ActionConstants.Delete, JobGrades.Resource, IsBasic: false),

        new("View Job Families", ActionConstants.View, JobFamilies.Resource, IsBasic: true),
        new("Create Job Families", ActionConstants.Create, JobFamilies.Resource, IsBasic: false),
        new("Update Job Families", ActionConstants.Update, JobFamilies.Resource, IsBasic: false),
        new("Activate Job Families", "Activate", JobFamilies.Resource, IsBasic: false),
        new("Delete Job Families", ActionConstants.Delete, JobFamilies.Resource, IsBasic: false),

        new("View Jobs", ActionConstants.View, Jobs.Resource, IsBasic: true),
        new("Create Jobs", ActionConstants.Create, Jobs.Resource, IsBasic: false),
        new("Update Jobs", ActionConstants.Update, Jobs.Resource, IsBasic: false),
        new("Activate Jobs", "Activate", Jobs.Resource, IsBasic: false),
        new("Delete Jobs", ActionConstants.Delete, Jobs.Resource, IsBasic: false),

        new("View Positions", ActionConstants.View, Positions.Resource, IsBasic: true),
        new("Create Positions", ActionConstants.Create, Positions.Resource, IsBasic: false),
        new("Update Positions", ActionConstants.Update, Positions.Resource, IsBasic: false),
        new("Activate Positions", "Activate", Positions.Resource, IsBasic: false),
        new("Delete Positions", ActionConstants.Delete, Positions.Resource, IsBasic: false),

        new("View Position Delegations", ActionConstants.View, PositionDelegations.Resource, IsBasic: true),
        new("Create Position Delegations", ActionConstants.Create, PositionDelegations.Resource, IsBasic: false),
        new("Update Position Delegations", ActionConstants.Update, PositionDelegations.Resource, IsBasic: false),
        new("Revoke Position Delegations", "Revoke", PositionDelegations.Resource, IsBasic: false),
        new("Delete Position Delegations", ActionConstants.Delete, PositionDelegations.Resource, IsBasic: false),

        new("View Document Types", ActionConstants.View, DocumentTypes.Resource, IsBasic: true),
    ];
}
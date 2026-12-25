using FSH.Framework.Shared.Constants;

namespace Villsource.BuzMag.Workflows.Contracts.Authorization;

public static class WorkflowsPermissions
{
    public static class UserActions
    {
        public const string Resource = "Workflows.UserActions";

        public const string View = $"Permissions.{Resource}.View";
        public const string Execute = $"Permissions.{Resource}.Execute";
    }

    public static IReadOnlyList<FshPermission> All { get; } =
    [
        new("View Workflow User Actions", ActionConstants.View, UserActions.Resource, IsBasic: true),
        new("Execute Workflow User Actions", "Execute", UserActions.Resource, IsBasic: true),
    ];
}

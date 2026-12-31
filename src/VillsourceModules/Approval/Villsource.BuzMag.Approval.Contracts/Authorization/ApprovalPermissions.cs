using FSH.Framework.Shared.Constants;

namespace Villsource.BuzMag.Approval.Contracts.Authorization;

public static class ApprovalPermissions
{
    public static class Documents
    {
        public const string Resource = "Approvals.Documents";
        public const string View = $"Permissions.{Resource}.View";
        public const string Withdraw = $"Permissions.{Resource}.Withdraw";
    }

    public static class Inbox
    {
        public const string Resource = "Approvals.Inbox";
        public const string View = $"Permissions.{Resource}.View";
    }

    public static class Actions
    {
        public const string Resource = "Approvals.Actions";
        public const string View = $"Permissions.{Resource}.View";
        public const string Execute = $"Permissions.{Resource}.Execute";
    }

    public static class Comments
    {
        public const string Resource = "Approvals.Comments";
        public const string Create = $"Permissions.{Resource}.Create";
    }

    public static IReadOnlyList<FshPermission> All { get; } =
    [
        new("View Approval Documents", ActionConstants.View, Documents.Resource, IsBasic: true),
        new("Withdraw Approval Document", "Withdraw", Documents.Resource, IsBasic: true),
        new("View Approval Inbox", ActionConstants.View, Inbox.Resource, IsBasic: true),
        new("View Approval Actions", ActionConstants.View, Actions.Resource, IsBasic: true),
        new("Execute Approval Action", "Execute", Actions.Resource, IsBasic: true),
        new("Create Approval Comment", ActionConstants.Create, Comments.Resource, IsBasic: true),
    ];
}

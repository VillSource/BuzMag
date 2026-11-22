using FSH.Framework.Shared.Constants;

namespace Villsource.Modules.CoreAi.Contracts.Authorization;

public static class CoreAiPermissions
{
    public static class Basic
    {
        public const string Resource = "CoreAi.Structur";
        public const string View = $"Permissions.{Resource}.View";
        public const string Create = $"Permissions.{Resource}.Create";
        public const string Update = $"Permissions.{Resource}.Update";
        public const string Delete = $"Permissions.{Resource}.Delete";
    }

    public static IReadOnlyList<FshPermission> All { get; } =
    [
        new("View CoreAi Structures", ActionConstants.View, Basic.Resource, IsBasic: true),
        new("Create CoreAi Structures", ActionConstants.Create, Basic.Resource, IsBasic: false),
        new("Update CoreAi Structures", ActionConstants.Update, Basic.Resource, IsBasic: false),
        new("Delete CoreAi Structures", ActionConstants.Delete, Basic.Resource, IsBasic: false),
    ];
}
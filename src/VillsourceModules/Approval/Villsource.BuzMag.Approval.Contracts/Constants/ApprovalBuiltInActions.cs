namespace Villsource.BuzMag.Approval.Contracts.Constants;

public static class ApprovalBuiltInActions
{
    public const string Approve = "Approve";
    public const string Reject = "Reject";
    public const string Return = "Return";
    public const string Withdraw = "Withdraw";
    public const string Acknowledge = "Acknowledge";

    private static readonly HashSet<string> BuiltInSet = new(StringComparer.OrdinalIgnoreCase)
    {
        Approve,
        Reject,
        Return,
        Withdraw,
        Acknowledge
    };

    public static bool IsBuiltIn(string action)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(action);
        return BuiltInSet.Contains(NormalizeActionKey(action));
    }

    public static string NormalizeActionKey(string action)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(action);
        return action.Trim();
    }
}

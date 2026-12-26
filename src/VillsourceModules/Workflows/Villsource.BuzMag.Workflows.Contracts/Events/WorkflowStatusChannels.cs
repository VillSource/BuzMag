namespace Villsource.BuzMag.Workflows.Contracts.Events;

/// <summary>
/// Builds normalized channel keys for workflow status update integration events
/// in the format <c>UpdateWfStatus:{sourceName}:{objectType}</c>.
/// </summary>
public static class WorkflowStatusChannels
{
    public const string Prefix = "UpdateWfStatus";

    public static string Build(string sourceName, string objectType)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(sourceName);
        ArgumentException.ThrowIfNullOrWhiteSpace(objectType);

#pragma warning disable CA1308 // Channel keys intentionally normalize sourceName and objectType to lowercase.
        string normalizedSource = sourceName.Trim().ToLowerInvariant();
        string normalizedObjectType = objectType.Trim().ToLowerInvariant();
#pragma warning restore CA1308

        return $"{Prefix}:{normalizedSource}:{normalizedObjectType}";
    }
}

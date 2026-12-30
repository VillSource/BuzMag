namespace Villsource.BuzMag.Workflows.Contracts.Constants;

/// <summary>
/// Well-known Elsa workflow input keys populated by the workflow start service
/// and read by workflow activities.
/// </summary>
public static class WorkflowInputKeys
{
    public const string SourceName = "sourceName";
    public const string ObjectType = "objectType";
    public const string CorrelationId = "correlationId";
    public const string Anchor = "anchor";
    public const string Initiator = "initiator";
    public const string Context = "context";
}

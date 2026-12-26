namespace Villsource.BuzMag.Leave.Contracts.Constants;

/// <summary>
/// Single source of truth for Leave module and document type identifiers
/// used across document registration, workflow launching, and status-channel subscriptions.
/// </summary>
public static class LeaveModuleConstants
{
    public const string ModuleName = "Leave";
    public const string LeaveRequestDocumentTypeCode = "LV";
    public const string LeaveRequestDocumentTypeName = "Leave Request";
}

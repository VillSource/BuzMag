namespace Villsource.BuzMag.Workflows.Features.v1.NotifyForAction;

/// <summary>
/// Consolidated recipient information resolved from the People and Organization modules
/// for workflow action notifications.
/// </summary>
public sealed record NotifyTargetDto(
    string? UserId,
    string PersonRefId,
    string FullName,
    string PrimaryWorkEmail,
    string? PositionRefId,
    string? PositionCode,
    string? PositionTitle,
    string? OrgUnitRefId,
    int? StepOrder = null,
    string? ResolutionSource = null);

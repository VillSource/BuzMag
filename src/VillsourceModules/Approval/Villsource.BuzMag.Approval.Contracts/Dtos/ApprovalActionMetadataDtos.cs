using System.Text.Json;

namespace Villsource.BuzMag.Approval.Contracts.Dtos;

/// <summary>
/// Persisted definition of an allowed action on an ApprovalStage, including its merged UI metadata JSON
/// so the frontend knows how to render standard and custom action buttons/dialogs.
/// </summary>
public sealed record ApprovalActionDefinitionDto(
    string Action,
    bool IsCustom,
    JsonElement Metadata);

public sealed record AvailableApprovalActionsDto(
    string DocumentRefId,
    string? ReviewRefId,
    string? StageRefId,
    string? StageName,
    string? Instructions,
    bool CanAct,
    bool CanComment,
    bool CanWithdraw,
    IReadOnlyList<ApprovalActionDefinitionDto> Actions);

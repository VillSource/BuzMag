using System.Text.Json;
using Villsource.BuzMag.Approval.Domain.ValueObjects;

namespace Villsource.BuzMag.Approval.Domain.Specs;

public sealed record OpenApprovalStageSpec
{
    private readonly JsonDocument? _shortCircuitActions;
    private readonly JsonDocument? _allowedActions;

    private OpenApprovalStageSpec(
        string stageName,
        string? instructions,
        StageQuorum quorum,
        JsonDocument? shortCircuitActions,
        JsonDocument? allowedActions,
        bool allowWithdrawal,
        string? bookmarkId,
        DateTimeOffset? dueAtUtc)
    {
        StageName = stageName;
        Instructions = instructions;
        Quorum = quorum;
        _shortCircuitActions = shortCircuitActions;
        _allowedActions = allowedActions;
        AllowWithdrawal = allowWithdrawal;
        BookmarkId = bookmarkId;
        DueAtUtc = dueAtUtc;
    }

    public string StageName { get; }
    public string? Instructions { get; }
    public StageQuorum Quorum { get; }
    public bool AllowWithdrawal { get; }
    public string? BookmarkId { get; }
    public DateTimeOffset? DueAtUtc { get; }

    public static OpenApprovalStageSpec Create(
        string stageName,
        StageQuorum quorum,
        string? instructions = null,
        JsonDocument? shortCircuitActions = null,
        JsonDocument? allowedActions = null,
        bool allowWithdrawal = true,
        string? bookmarkId = null,
        DateTimeOffset? dueAtUtc = null)
    {
        ArgumentNullException.ThrowIfNull(quorum);
        ValidateOptionalJsonArray(shortCircuitActions, nameof(shortCircuitActions));
        ValidateOptionalJsonArray(allowedActions, nameof(allowedActions));

        return new OpenApprovalStageSpec(
            DomainText.Required(stageName, ApprovalRules.MaxStageNameLength),
            DomainText.Optional(instructions, ApprovalRules.MaxInstructionsLength),
            quorum,
            shortCircuitActions,
            allowedActions,
            allowWithdrawal,
            DomainText.Optional(bookmarkId, ApprovalRules.MaxWorkflowIdLength),
            dueAtUtc);
    }

    internal JsonDocument CloneShortCircuitActions() => DomainJson.CloneArrayOrEmpty(_shortCircuitActions);

    internal JsonDocument CloneAllowedActions() => DomainJson.CloneArrayOrEmpty(_allowedActions);

    private static void ValidateOptionalJsonArray(JsonDocument? document, string paramName)
    {
        if (document is not null && document.RootElement.ValueKind != JsonValueKind.Array)
        {
            throw new ArgumentException("Expected a JSON array value.", paramName);
        }
    }
}

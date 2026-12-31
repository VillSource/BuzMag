using System.Text.Json;
using Villsource.BuzMag.Approval.Domain.ValueObjects;

namespace Villsource.BuzMag.Approval.Domain.Specs;

public sealed record ReviewDecisionSpec
{
    private readonly JsonDocument? _actionInput;

    private ReviewDecisionSpec(
        string decision,
        bool isCustomAction,
        string? comment,
        JsonDocument? actionInput,
        ApprovalActor actor,
        string? onBehalfOfPersonRefId)
    {
        Decision = decision;
        IsCustomAction = isCustomAction;
        Comment = comment;
        _actionInput = actionInput;
        Actor = actor;
        OnBehalfOfPersonRefId = onBehalfOfPersonRefId;
    }

    public string Decision { get; }
    public bool IsCustomAction { get; }
    public string? Comment { get; }
    public ApprovalActor Actor { get; }
    public string? OnBehalfOfPersonRefId { get; }

    public static ReviewDecisionSpec Create(
        string decision,
        bool isCustomAction,
        ApprovalActor actor,
        string? comment = null,
        JsonDocument? actionInput = null,
        string? onBehalfOfPersonRefId = null)
    {
        ArgumentNullException.ThrowIfNull(actor);

        if (!actor.HasUser)
        {
            throw new ArgumentException("Decision actor must have a UserId.", nameof(actor));
        }

        return new ReviewDecisionSpec(
            DomainText.Required(decision, ApprovalRules.MaxActionLength),
            isCustomAction,
            DomainText.Optional(comment, ApprovalRules.MaxCommentLength),
            actionInput,
            actor,
            DomainText.Optional(onBehalfOfPersonRefId, ApprovalRules.MaxRefIdLength));
    }

    internal JsonDocument? CloneActionInput() => DomainJson.CloneOptional(_actionInput);
}

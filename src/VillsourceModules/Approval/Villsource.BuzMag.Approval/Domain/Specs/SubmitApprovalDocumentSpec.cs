using System.Text.Json;
using Villsource.BuzMag.Approval.Domain.ValueObjects;

namespace Villsource.BuzMag.Approval.Domain.Specs;

public sealed record SubmitApprovalDocumentSpec
{
    private readonly JsonDocument _payload;

    private SubmitApprovalDocumentSpec(
        ApprovalSourceIdentity source,
        int attemptNo,
        string title,
        ApprovalAnchor anchor,
        ApprovalActor initiator,
        bool isOnBehalf,
        JsonDocument payload,
        ApprovalWorkflowRef workflow,
        DateTimeOffset submittedAtUtc)
    {
        Source = source;
        AttemptNo = attemptNo;
        Title = title;
        Anchor = anchor;
        Initiator = initiator;
        IsOnBehalf = isOnBehalf;
        _payload = payload;
        Workflow = workflow;
        SubmittedAtUtc = submittedAtUtc;
    }

    public ApprovalSourceIdentity Source { get; }
    public int AttemptNo { get; }
    public string Title { get; }
    public ApprovalAnchor Anchor { get; }
    public ApprovalActor Initiator { get; }
    public bool IsOnBehalf { get; }
    public ApprovalWorkflowRef Workflow { get; }
    public DateTimeOffset SubmittedAtUtc { get; }

    public static SubmitApprovalDocumentSpec Create(
        ApprovalSourceIdentity source,
        int attemptNo,
        string title,
        ApprovalAnchor anchor,
        ApprovalActor initiator,
        JsonDocument payload,
        ApprovalWorkflowRef workflow,
        DateTimeOffset submittedAtUtc,
        bool? isOnBehalf = null)
    {
        ArgumentNullException.ThrowIfNull(source);
        ArgumentNullException.ThrowIfNull(anchor);
        ArgumentNullException.ThrowIfNull(initiator);
        ArgumentNullException.ThrowIfNull(payload);
        ArgumentNullException.ThrowIfNull(workflow);

        if (attemptNo <= 0)
        {
            throw new ArgumentOutOfRangeException(nameof(attemptNo), "AttemptNo must be greater than zero.");
        }

        if (!initiator.HasUser)
        {
            throw new ArgumentException("Initiator must have a UserId.", nameof(initiator));
        }

        string normalizedTitle = DomainText.Required(title, ApprovalRules.MaxTitleLength);
        bool resolvedOnBehalf = isOnBehalf ?? initiator.IsOnBehalfOf(anchor);

        return new SubmitApprovalDocumentSpec(
            source,
            attemptNo,
            normalizedTitle,
            anchor,
            initiator,
            resolvedOnBehalf,
            payload,
            workflow,
            submittedAtUtc);
    }

    internal JsonDocument ClonePayload() => DomainJson.CloneRequired(_payload);
}

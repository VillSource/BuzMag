using System.Text.Json;
using Villsource.BuzMag.Approval.Contracts.Constants;
using Villsource.BuzMag.Approval.Domain.ValueObjects;

namespace Villsource.BuzMag.Approval.Domain.Specs;

public sealed record ApprovalLogEntrySpec
{
    private readonly JsonDocument? _data;

    private ApprovalLogEntrySpec(
        ApprovalLogEventType eventType,
        DateTimeOffset occurredAtUtc,
        Guid? stageId,
        Guid? reviewId,
        string? action,
        ApprovalActor actor,
        string? onBehalfOfPersonRefId,
        string? comment,
        JsonDocument? data)
    {
        EventType = eventType;
        OccurredAtUtc = occurredAtUtc;
        StageId = stageId;
        ReviewId = reviewId;
        Action = action;
        Actor = actor;
        OnBehalfOfPersonRefId = onBehalfOfPersonRefId;
        Comment = comment;
        _data = data;
    }

    public ApprovalLogEventType EventType { get; }
    public DateTimeOffset OccurredAtUtc { get; }
    public Guid? StageId { get; }
    public Guid? ReviewId { get; }
    public string? Action { get; }
    public ApprovalActor Actor { get; }
    public string? OnBehalfOfPersonRefId { get; }
    public string? Comment { get; }

    public static ApprovalLogEntrySpec Create(
        ApprovalLogEventType eventType,
        DateTimeOffset occurredAtUtc,
        Guid? stageId = null,
        Guid? reviewId = null,
        string? action = null,
        ApprovalActor? actor = null,
        string? onBehalfOfPersonRefId = null,
        string? comment = null,
        JsonDocument? data = null) =>
        new(
            eventType,
            occurredAtUtc,
            stageId,
            reviewId,
            DomainText.Optional(action, ApprovalRules.MaxActionLength),
            actor ?? ApprovalActor.System,
            DomainText.Optional(onBehalfOfPersonRefId, ApprovalRules.MaxRefIdLength),
            DomainText.Optional(comment, ApprovalRules.MaxCommentLength),
            data);

    internal static ApprovalLogEntrySpec CreateTrusted(
        ApprovalLogEventType eventType,
        DateTimeOffset occurredAtUtc,
        Guid? stageId = null,
        Guid? reviewId = null,
        string? action = null,
        ApprovalActor? actor = null,
        string? onBehalfOfPersonRefId = null,
        string? comment = null,
        JsonDocument? data = null) =>
        new(
            eventType,
            occurredAtUtc,
            stageId,
            reviewId,
            action,
            actor ?? ApprovalActor.System,
            onBehalfOfPersonRefId,
            comment,
            data);

    internal JsonDocument? CloneData() => DomainJson.CloneOptional(_data);
}

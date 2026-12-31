using Villsource.BuzMag.Approval.Contracts.Constants;

namespace Villsource.BuzMag.Approval.Domain.ValueObjects;

public sealed record StageQuorum
{
    private static readonly string[] DefaultParallelShortCircuitActions =
    [
        ApprovalBuiltInActions.Reject,
        ApprovalBuiltInActions.Return,
    ];

    private StageQuorum(ApprovalStageMode mode, int requiredCount, decimal? requiredPercent)
    {
        Mode = mode;
        RequiredCount = requiredCount;
        RequiredPercent = requiredPercent;
    }

    public ApprovalStageMode Mode { get; }
    public int RequiredCount { get; }
    public decimal? RequiredPercent { get; }

    public static StageQuorum Create(
        ApprovalStageMode mode,
        int requiredCount,
        decimal? requiredPercent = null)
    {
        if (requiredCount < 0)
        {
            throw new ArgumentOutOfRangeException(nameof(requiredCount), "RequiredCount cannot be negative.");
        }

        if (requiredPercent is < 0m or > 100m)
        {
            throw new ArgumentOutOfRangeException(nameof(requiredPercent), "RequiredPercent must be between 0 and 100.");
        }

        return new StageQuorum(mode, requiredCount, requiredPercent);
    }

    public static StageQuorum ForApprovers(
        ApprovalStageMode mode,
        int approverCount,
        int requestedRequiredCount = 1,
        decimal? requestedRequiredPercent = null)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(approverCount);

        return mode switch
        {
            ApprovalStageMode.Single or ApprovalStageMode.FirstResponder =>
                new StageQuorum(mode, 1, null),
            ApprovalStageMode.ParallelAll or ApprovalStageMode.ParallelCollectAll =>
                new StageQuorum(mode, approverCount, null),
            ApprovalStageMode.ParallelQuorum =>
                new StageQuorum(
                    mode,
                    Math.Clamp(requestedRequiredCount <= 0 ? 1 : requestedRequiredCount, 1, approverCount),
                    null),
            ApprovalStageMode.ParallelPercent =>
                CreatePercentQuorum(approverCount, requestedRequiredPercent),
            _ => new StageQuorum(mode, 1, null),
        };
    }

    public int ComputeRequiredApprovals(int totalCount)
    {
        int maxRequired = Math.Max(1, totalCount);
        if (Mode == ApprovalStageMode.ParallelPercent && RequiredPercent.HasValue)
        {
            int computed = (int)Math.Ceiling(totalCount * RequiredPercent.Value / 100m);
            return Math.Clamp(computed, 1, maxRequired);
        }

        int targetCount = RequiredCount <= 0 ? 1 : RequiredCount;
        return Math.Clamp(targetCount, 1, maxRequired);
    }

    public IReadOnlyList<string>? DefaultShortCircuitActions =>
        Mode is ApprovalStageMode.ParallelAll
            or ApprovalStageMode.ParallelQuorum
            or ApprovalStageMode.ParallelPercent
            ? DefaultParallelShortCircuitActions
            : null;

    private static StageQuorum CreatePercentQuorum(int approverCount, decimal? requestedPercent)
    {
        decimal clampedPercent = Math.Clamp(requestedPercent ?? 50m, 1m, 100m);
        int required = (int)Math.Ceiling(approverCount * clampedPercent / 100m);
        return new StageQuorum(
            ApprovalStageMode.ParallelPercent,
            Math.Clamp(required, 1, approverCount),
            clampedPercent);
    }
}

namespace Villsource.BuzMag.Approval.Domain.Evaluation;

public sealed record StageEvaluationOutcome(
    bool StageCompleted,
    string? WinningOutcome,
    int ApprovedCount,
    int RejectedCount)
{
    public bool HasWinningOutcome => StageCompleted && !string.IsNullOrWhiteSpace(WinningOutcome);
}

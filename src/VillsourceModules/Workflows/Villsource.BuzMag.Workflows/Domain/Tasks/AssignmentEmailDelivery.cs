namespace Villsource.BuzMag.Workflows.Domain.Tasks;

// Publication and email delivery can succeed independently. Keep the send budget
// across job replays without modifying the assignment's optimistic concurrency token.
internal sealed class AssignmentEmailDelivery
{
    internal const int RetryLimit = 3;

    public required string TenantId { get; init; }
    public required Guid AssignmentId { get; init; }
    public int Attempts { get; private set; }
    public DateTime? SentAtUtc { get; private set; }

    internal bool CanSend => SentAtUtc is null && Attempts <= RetryLimit;

    internal void BeginAttempt() => Attempts++;
    internal void MarkSent() => SentAtUtc = DateTime.UtcNow;
}

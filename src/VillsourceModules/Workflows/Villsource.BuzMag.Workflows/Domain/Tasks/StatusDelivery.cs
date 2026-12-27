namespace Villsource.BuzMag.Workflows.Domain.Tasks;

public sealed class StatusDelivery
{
    public Guid Id { get; init; } = Guid.CreateVersion7();
    public required string InstanceId { get; init; }
    public required string Consumer { get; init; }
    public required Guid EventId { get; init; }
    public long Revision { get; init; }
}

using FSH.Framework.Eventing.Abstractions;
using Mediator;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Villsource.FSH.Modules.Organization.Contracts.Events;
using Villsource.FSH.Modules.Organization.Contracts.v1.Positions.Queries;
using Villsource.FSH.Modules.People.Data;

namespace Villsource.FSH.Modules.People.Events;

public sealed partial class OrganizationPositionSyncHandler(
    PeopleDbContext dbContext,
    ISender mediator,
    ILogger<OrganizationPositionSyncHandler> logger) :
    IIntegrationEventHandler<PositionDeactivatedIntegrationEvent>
{
    public async Task HandleAsync(PositionDeactivatedIntegrationEvent @event, CancellationToken ct = default)
    {
        ArgumentNullException.ThrowIfNull(@event);

        var nowUtc = DateTimeOffset.UtcNow;
        var matchingAssignments = await dbContext.PositionAssignments
            .Where(a => a.PositionCode == @event.Code && (!a.EffectiveTo.HasValue || a.EffectiveTo > nowUtc))
            .ToListAsync(ct)
            .ConfigureAwait(false);

        if (matchingAssignments.Count == 0)
        {
            return;
        }

        // Batch by distinct PositionRefId so multiple incumbents on the same position trigger only 1 Mediator lookup.
        var groupedByPosition = matchingAssignments
            .GroupBy(a => a.PositionRefId, StringComparer.Ordinal);

        foreach (var group in groupedByPosition)
        {
            try
            {
                var pos = await mediator
                    .Send(new GetPositionByRefIdQuery(group.Key), ct)
                    .ConfigureAwait(false);

                if (string.IsNullOrWhiteSpace(pos.OrgUnitRefId))
                {
                    continue;
                }

                foreach (var assignment in group)
                {
                    assignment.SyncPositionSnapshot(
                        pos.Code,
                        pos.InternationalTitle,
                        pos.OrgUnitRefId,
                        pos.CostCenter?.RefId);
                }
            }
#pragma warning disable CA1031 // Best-effort denormalized snapshot sync
            catch (Exception ex)
            {
                LogSyncFailed(group.Key, ex);
            }
#pragma warning restore CA1031
        }

        await dbContext.SaveChangesAsync(ct).ConfigureAwait(false);
    }

    [LoggerMessage(Level = LogLevel.Warning, Message = "Failed to refresh position snapshot for PositionRefId {PositionRefId}")]
    private partial void LogSyncFailed(string positionRefId, Exception exception);
}

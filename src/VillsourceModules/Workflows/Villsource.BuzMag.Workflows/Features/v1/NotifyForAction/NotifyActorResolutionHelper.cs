using Microsoft.EntityFrameworkCore;
using Villsource.BuzMag.People.Contracts.Services;
using Villsource.BuzMag.People.Contracts.Services.Dtos;
using Villsource.BuzMag.Workflows.Contracts.v1.NotifyForAction;
using Villsource.BuzMag.Workflows.Data;

namespace Villsource.BuzMag.Workflows.Features.v1.NotifyForAction;

/// <summary>
/// Shared helper that resolves the anchor person from a <see cref="NotifyForActionRequested"/>
/// (either by <c>ActorId</c> as a Person reference ID, or falling back to the workflow task owner).
/// </summary>
public sealed class NotifyActorResolutionHelper(
    IPeopleDirectoryService peopleDirectoryService,
    WorkflowsDbContext dbContext)
{
    public async Task<PersonDirectoryDto?> ResolveAnchorPersonAsync(
        NotifyForActionRequested request,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(request);

        if (!string.IsNullOrWhiteSpace(request.ActorId))
        {
            return await peopleDirectoryService
                .GetPersonByRefIdAsync(request.ActorId.Trim(), cancellationToken: cancellationToken)
                .ConfigureAwait(false);
        }

        Guid? ownerUserId = await dbContext.WorkflowTasks
            .AsNoTracking()
            .Where(t => t.InstanceId == request.WorkflowInstanceId)
            .Select(t => (Guid?)t.OwnerUserId)
            .FirstOrDefaultAsync(cancellationToken)
            .ConfigureAwait(false);

        if (ownerUserId is null || ownerUserId.Value == Guid.Empty)
        {
            return null;
        }

        return await peopleDirectoryService
            .GetPersonByUserIdAsync(ownerUserId.Value.ToString(), cancellationToken: cancellationToken)
            .ConfigureAwait(false);
    }
}

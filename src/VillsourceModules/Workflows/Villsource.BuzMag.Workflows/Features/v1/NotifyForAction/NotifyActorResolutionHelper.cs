using Microsoft.EntityFrameworkCore;
using Villsource.BuzMag.People.Contracts.Services;
using Villsource.BuzMag.People.Contracts.Services.Dtos;
using Villsource.BuzMag.Workflows.Contracts.v1.NotifyForAction;
using Villsource.BuzMag.Workflows.Data;

namespace Villsource.BuzMag.Workflows.Features.v1.NotifyForAction;

/// <summary>
/// Shared helper that resolves the anchor person from a <see cref="NotifyForActionRequested"/>
/// by <c>ActorId</c> (falling back to the <c>WorkflowTask.Anchor</c> for the workflow instance)
/// as a Person reference ID.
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

        string? anchorRefId = string.IsNullOrWhiteSpace(request.ActorId)
            ? null
            : request.ActorId.Trim();

        if (anchorRefId is null && !string.IsNullOrWhiteSpace(request.WorkflowInstanceId))
        {
            anchorRefId = await dbContext.WorkflowTasks
                .AsNoTracking()
                .Where(x => x.WorkflowInstanceId == request.WorkflowInstanceId.Trim())
                .Select(x => x.Anchor)
                .FirstOrDefaultAsync(cancellationToken)
                .ConfigureAwait(false);
        }

        if (string.IsNullOrWhiteSpace(anchorRefId))
        {
            return null;
        }

        return await peopleDirectoryService
            .GetPersonByRefIdAsync(anchorRefId.Trim(), cancellationToken: cancellationToken)
            .ConfigureAwait(false);
    }
}

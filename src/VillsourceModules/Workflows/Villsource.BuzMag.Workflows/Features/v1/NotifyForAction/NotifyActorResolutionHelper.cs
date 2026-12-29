using Villsource.BuzMag.People.Contracts.Services;
using Villsource.BuzMag.People.Contracts.Services.Dtos;
using Villsource.BuzMag.Workflows.Contracts.v1.NotifyForAction;

namespace Villsource.BuzMag.Workflows.Features.v1.NotifyForAction;

/// <summary>
/// Shared helper that resolves the anchor person from a <see cref="NotifyForActionRequested"/>
/// by <c>ActorId</c> as a Person reference ID.
/// </summary>
public sealed class NotifyActorResolutionHelper(IPeopleDirectoryService peopleDirectoryService)
{
    public async Task<PersonDirectoryDto?> ResolveAnchorPersonAsync(
        NotifyForActionRequested request,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(request);

        if (string.IsNullOrWhiteSpace(request.ActorId))
        {
            return null;
        }

        return await peopleDirectoryService
            .GetPersonByRefIdAsync(request.ActorId.Trim(), cancellationToken: cancellationToken)
            .ConfigureAwait(false);
    }
}

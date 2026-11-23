namespace Villsource.FSH.Modules.Organization.Contracts.Services;

/// <summary>
/// Optional cross-module provider that supplies active headcount occupancy counts
/// for organizational positions (e.g., implemented by the Employees module).
/// </summary>
public interface IPositionOccupancyProvider
{
    /// <summary>
    /// Returns the number of active headcount-consuming occupants for each requested position reference ID.
    /// </summary>
    /// <param name="positionRefIds">Position reference IDs to inspect.</param>
    /// <param name="asOfUtc">Optional UTC timestamp at which occupancy is evaluated (defaults to UTC now).</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>Mapping of position reference ID to active filled count.</returns>
    Task<IReadOnlyDictionary<string, int>> GetActiveOccupancyCountsAsync(
        IReadOnlyCollection<string> positionRefIds,
        DateTimeOffset? asOfUtc = null,
        CancellationToken cancellationToken = default);
}

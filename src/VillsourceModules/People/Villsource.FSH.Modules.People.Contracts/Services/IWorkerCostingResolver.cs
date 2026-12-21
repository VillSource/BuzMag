using Villsource.FSH.Modules.People.Contracts.Services.Dtos;

namespace Villsource.FSH.Modules.People.Contracts.Services;

/// <summary>
/// Cross-module ERP costing resolver used by Finance/GL, Expense Claims, Project Costing, and Payroll
/// to obtain a worker's effective Cost Center percentage distribution at any point in time.
/// </summary>
public interface IWorkerCostingResolver
{
    Task<WorkerEffectiveCostingDto?> ResolveWorkerCostAllocationsAsync(
        string workRelationshipRefId,
        DateTimeOffset? asOfUtc = null,
        CancellationToken cancellationToken = default);
}

using FSH.Framework.Shared.Persistence;
using Mediator;

namespace Villsource.BuzMag.Workflows.Contracts.v1.Tasks;

public sealed record ListTasksQuery(bool AwaitingAction, string? Status = null)
    : IQuery<PagedResponse<WorkflowTaskDto>>, IPagedQuery
{
    public static IReadOnlyList<string> AllowedStatuses { get; } = ["Starting", "Running", "Completed", "Cancelled", "Failed"];

    public int? PageNumber { get; set; }
    public int? PageSize { get; set; }
    public string? Sort { get; set; }
}

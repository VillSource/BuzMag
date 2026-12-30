namespace Villsource.BuzMag.Workflows.Contracts.Services;

public interface IWorkflowTaskService
{
    Task UpdateStatusAsync(
        string workflowInstanceId,
        string status,
        Dictionary<string, object?>? context = null,
        CancellationToken cancellationToken = default);
}
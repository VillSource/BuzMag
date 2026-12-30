using Microsoft.EntityFrameworkCore;
using Villsource.BuzMag.Workflows.Contracts.Services;
using Villsource.BuzMag.Workflows.Data;

namespace Villsource.BuzMag.Workflows.Services;

public sealed class WorkflowTaskService(WorkflowsDbContext dbContext) : IWorkflowTaskService
{
    public async Task UpdateStatusAsync(string workflowInstanceId, string status,
        Dictionary<string, object?>? context = null,
        CancellationToken cancellationToken = default)
    {
        var workflowTasks = await dbContext.WorkflowTasks
            .FirstAsync(x => x.WorkflowInstanceId == workflowInstanceId, cancellationToken)
            .ConfigureAwait(false);
        
        workflowTasks.UpdateStatus(status);
        
        await dbContext.SaveChangesAsync(cancellationToken);
    }
}
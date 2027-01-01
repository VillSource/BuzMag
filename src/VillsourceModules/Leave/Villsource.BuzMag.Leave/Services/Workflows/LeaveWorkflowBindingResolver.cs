using Microsoft.EntityFrameworkCore;
using Villsource.BuzMag.Leave.Data;
using Villsource.BuzMag.Leave.Domain.Identifiers;
using Villsource.BuzMag.Leave.Domain.ValueObjects;
using Villsource.BuzMag.Leave.Domain.Workflows;

namespace Villsource.BuzMag.Leave.Services.Workflows;

public interface ILeaveWorkflowBindingResolver
{
    Task<LeaveWorkflowBinding?> ResolveForSubmissionAsync(
        LeaveTypeId leaveTypeId,
        BranchRefId? branchRefId,
        CancellationToken cancellationToken = default);
}

public sealed class LeaveWorkflowBindingResolver(LeaveDbContext dbContext) : ILeaveWorkflowBindingResolver
{
    public async Task<LeaveWorkflowBinding?> ResolveForSubmissionAsync(
        LeaveTypeId leaveTypeId,
        BranchRefId? branchRefId,
        CancellationToken cancellationToken = default)
    {
        List<LeaveWorkflowBinding> activeBindings = await dbContext.LeaveWorkflowBindings
            .AsNoTracking()
            .Where(x => x.TriggerKey == WorkflowTriggerKey.Default && x.IsActive)
            .ToListAsync(cancellationToken)
            .ConfigureAwait(false);

        return LeaveWorkflowBindingTierEvaluator.SelectBestMatch(activeBindings, leaveTypeId, branchRefId);
    }
}

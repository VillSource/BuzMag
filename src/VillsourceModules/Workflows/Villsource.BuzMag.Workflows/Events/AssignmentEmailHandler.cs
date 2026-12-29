using Finbuckle.MultiTenant.Abstractions;
using FSH.Framework.Eventing.Abstractions;
using FSH.Framework.Shared.Multitenancy;
using Hangfire;
using Villsource.BuzMag.Workflows.Contracts.Events;
using Villsource.BuzMag.Workflows.Jobs;

namespace Villsource.BuzMag.Workflows.Events;

internal sealed class AssignmentEmailHandler(
    IBackgroundJobClient jobs,
    IMultiTenantContextAccessor<AppTenantInfo> tenant) : IIntegrationEventHandler<UserActionWorkflowWaited>
{
    public Task HandleAsync(UserActionWorkflowWaited @event, CancellationToken ct = default)
    {
        ArgumentNullException.ThrowIfNull(@event);
        ct.ThrowIfCancellationRequested();
        string? tenantId = @event.TenantId;
        if (string.IsNullOrWhiteSpace(tenantId) || tenant.MultiTenantContext.TenantInfo?.Id != tenantId)
        {
            throw new InvalidOperationException("Workflow assignment tenant mismatch.");
        }

        // Never serialize addresses, document content or snapshots into Hangfire.
        string jobId = jobs.Enqueue<AssignmentEmailJob>(job =>
            job.SendAsync(tenantId, @event.Id, @event.AssigneeUserId, CancellationToken.None));
        if (string.IsNullOrEmpty(jobId))
        {
            throw new InvalidOperationException("Unable to queue workflow assignment email.");
        }

        return Task.CompletedTask;
    }
}

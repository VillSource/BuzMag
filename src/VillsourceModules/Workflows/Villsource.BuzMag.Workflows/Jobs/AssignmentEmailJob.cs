using Finbuckle.MultiTenant.Abstractions;
using FSH.Framework.Shared.Multitenancy;
using Hangfire;
using Microsoft.Extensions.DependencyInjection;
using Villsource.BuzMag.Workflows.Domain.Tasks;
using Villsource.BuzMag.Workflows.Services;

namespace Villsource.BuzMag.Workflows.Jobs;

public sealed class AssignmentEmailJob(IServiceScopeFactory scopes)
{
    [Queue("email")]
    [DisableConcurrentExecution("workflow-email:{0}:{1}", 60)]
    [AutomaticRetry(Attempts = AssignmentEmailDelivery.RetryLimit, DelaysInSeconds = [30, 120, 600])]
    public async Task SendAsync(string tenantId, Guid assignmentId, Guid assigneeId, CancellationToken ct = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(tenantId);
        ct.ThrowIfCancellationRequested();
        await using var scope = scopes.CreateAsyncScope();
        var tenants = scope.ServiceProvider.GetRequiredService<IMultiTenantStore<AppTenantInfo>>();
        AppTenantInfo? tenant = await tenants.GetAsync(tenantId).ConfigureAwait(false);
        if (tenant is not { IsActive: true } || tenant.Id != tenantId)
        {
            return;
        }

        await WorkflowTenantScope.RunAsync(scopes, tenant, (services, token) =>
            services.GetRequiredService<AssignmentEmailSender>().SendAsync(tenantId, assignmentId, assigneeId, token), ct)
            .ConfigureAwait(false);
    }
}

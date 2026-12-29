using Finbuckle.MultiTenant.Abstractions;
using FSH.Framework.Shared.Multitenancy;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;

namespace Villsource.BuzMag.Workflows.Services;

// A pending row is also the durable delivery request. Observe committed Elsa state,
// never the transient removal of a bookmark during execution of a competing branch.
public sealed class WorkflowTaskWorker(IServiceScopeFactory scopes, ILogger<WorkflowTaskWorker> logger) : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        using var timer = new PeriodicTimer(TimeSpan.FromSeconds(10));
        while (await timer.WaitForNextTickAsync(stoppingToken).ConfigureAwait(false))
        {
            try
            {
                await using var scope = scopes.CreateAsyncScope();
                var store = scope.ServiceProvider.GetRequiredService<IMultiTenantStore<AppTenantInfo>>();
                var tenants = await store.GetAllAsync().ConfigureAwait(false);
                foreach (var tenant in tenants.Where(t => t.IsActive))
                {
                    try
                    {
                        await WorkflowTenantScope.RunAsync(scopes, tenant, static (services, ct) =>
                            services.GetRequiredService<WorkflowTaskSync>().RunAsync(ct), stoppingToken).ConfigureAwait(false);
                    }
                    catch (Exception ex) when (!stoppingToken.IsCancellationRequested)
                    {
                        logger.LogError(ex, "Workflow task sync failed for tenant {TenantId}", tenant.Id);
                    }
                }
            }
            catch (Exception ex) when (!stoppingToken.IsCancellationRequested)
            {
                logger.LogError(ex, "Unable to enumerate workflow tenants");
            }
        }
    }
}

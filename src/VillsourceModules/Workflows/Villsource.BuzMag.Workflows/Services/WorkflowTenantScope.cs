using Elsa.Common.Multitenancy;
using Finbuckle.MultiTenant;
using Finbuckle.MultiTenant.Abstractions;
using FSH.Framework.Shared.Multitenancy;
using Microsoft.Extensions.DependencyInjection;

namespace Villsource.BuzMag.Workflows.Services;

internal static class WorkflowTenantScope
{
    // Background jobs have no request context. Establish both tenant scopes
    // before resolving any workflow, persistence or identity service.
    internal static async Task RunAsync(IServiceScopeFactory scopes, AppTenantInfo tenant,
        Func<IServiceProvider, CancellationToken, Task> action, CancellationToken ct)
    {
        await using var scope = scopes.CreateAsyncScope();
        IServiceProvider services = scope.ServiceProvider;
        services.GetRequiredService<IMultiTenantContextSetter>().MultiTenantContext = new MultiTenantContext<AppTenantInfo>(tenant);
        await using var elsa = services.GetRequiredService<ITenantScopeFactory>().CreateScope(
            new Tenant { Id = tenant.Id, Name = tenant.Name ?? tenant.Id });
        await action(elsa.ServiceProvider, ct).ConfigureAwait(false);
    }
}

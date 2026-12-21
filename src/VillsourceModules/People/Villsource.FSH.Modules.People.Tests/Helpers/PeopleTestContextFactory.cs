using Finbuckle.MultiTenant;
using Finbuckle.MultiTenant.Abstractions;
using FSH.Framework.Shared.Multitenancy;
using FSH.Framework.Shared.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Options;
using NSubstitute;
using Villsource.FSH.Modules.Organization.Data;
using Villsource.FSH.Modules.People.Data;

namespace Villsource.FSH.Modules.People.Tests.Helpers;

internal sealed class PeopleTestContextFactory
{
    private const string DefaultTenantId = "tenant-people";
    private readonly TestTenantAccessor _tenantAccessor = new();

    public PeopleTestContextFactory(string tenantId = DefaultTenantId)
    {
        SetTenant(tenantId);
    }

    public void SetTenant(string tenantId) =>
        ((IMultiTenantContextSetter)_tenantAccessor).MultiTenantContext =
            new MultiTenantContext<AppTenantInfo>(new AppTenantInfo(tenantId, tenantId));

    public PeopleDbContext CreatePeopleContext(string? dbName = null)
    {
        var options = new DbContextOptionsBuilder<PeopleDbContext>()
            .UseInMemoryDatabase(dbName ?? $"people-test-{Guid.NewGuid():N}")
            .Options;

        var settings = Options.Create(new DatabaseOptions());
        var environment = Substitute.For<IHostEnvironment>();
        environment.EnvironmentName.Returns("Development");

        return new PeopleDbContext(_tenantAccessor, options, settings, environment);
    }

    public OrganizationDbContext CreateOrganizationContext(string? dbName = null)
    {
        var options = new DbContextOptionsBuilder<OrganizationDbContext>()
            .UseInMemoryDatabase(dbName ?? $"org-test-{Guid.NewGuid():N}")
            .Options;

        var settings = Options.Create(new DatabaseOptions());
        var environment = Substitute.For<IHostEnvironment>();
        environment.EnvironmentName.Returns("Development");

        return new OrganizationDbContext(_tenantAccessor, options, settings, environment);
    }

    private sealed class TestTenantAccessor : IMultiTenantContextAccessor<AppTenantInfo>, IMultiTenantContextSetter
    {
        private IMultiTenantContext<AppTenantInfo> _context = new MultiTenantContext<AppTenantInfo>(new AppTenantInfo());

        public IMultiTenantContext<AppTenantInfo> MultiTenantContext => _context;

        IMultiTenantContext IMultiTenantContextAccessor.MultiTenantContext => _context;

        IMultiTenantContext IMultiTenantContextSetter.MultiTenantContext
        {
            set => _context = (IMultiTenantContext<AppTenantInfo>)value;
        }
    }
}

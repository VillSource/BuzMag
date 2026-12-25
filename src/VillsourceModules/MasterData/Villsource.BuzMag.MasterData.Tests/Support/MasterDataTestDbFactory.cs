using Finbuckle.MultiTenant;
using Finbuckle.MultiTenant.Abstractions;
using FSH.Framework.Shared.Multitenancy;
using FSH.Framework.Shared.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.FileProviders;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Options;
using Villsource.BuzMag.MasterData.Data;

namespace Villsource.BuzMag.MasterData.Tests.Support;

internal static class MasterDataTestDbFactory
{
    internal static MasterDataDbContext Create(string? dbName = null, string tenantId = "tenant-test")
    {
        var options = new DbContextOptionsBuilder<MasterDataDbContext>()
            .UseInMemoryDatabase(dbName ?? $"masterdata-test-{Guid.NewGuid():N}")
            .Options;

        var tenantAccessor = new StubTenantAccessor(tenantId);

        var dbOptions = Options.Create(new DatabaseOptions
        {
            Provider = "inmemory",
            ConnectionString = string.Empty
        });

        return new MasterDataDbContext(tenantAccessor, options, dbOptions, new StubHostEnvironment());
    }

    private sealed class StubTenantAccessor(string tenantId) : IMultiTenantContextAccessor<AppTenantInfo>
    {
        public IMultiTenantContext<AppTenantInfo> MultiTenantContext { get; set; } =
            new MultiTenantContext<AppTenantInfo>(
                new AppTenantInfo(tenantId, tenantId, string.Empty, "test@buzmag.local", "test"));

        IMultiTenantContext IMultiTenantContextAccessor.MultiTenantContext => MultiTenantContext;
    }

    private sealed class StubHostEnvironment : IHostEnvironment
    {
        public string EnvironmentName { get; set; } = "Testing";
        public string ApplicationName { get; set; } = "MasterData.Tests";
        public string ContentRootPath { get; set; } = AppContext.BaseDirectory;
        public IFileProvider ContentRootFileProvider { get; set; } = new NullFileProvider();
    }
}

using Finbuckle.MultiTenant;
using Finbuckle.MultiTenant.Abstractions;
using FSH.Framework.Shared.Multitenancy;
using FSH.Framework.Shared.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Options;
using NSubstitute;
using Villsource.BuzMag.TimeAttendance.Data;

namespace Villsource.BuzMag.TimeAttendance.Tests.Helpers;

internal sealed class TimeAttendanceTestContextFactory
{
    private const string DefaultTenantId = "tenant-time-attendance";
    private readonly TestTenantAccessor _tenantAccessor = new();

    public TimeAttendanceTestContextFactory(string tenantId = DefaultTenantId)
    {
        SetTenant(tenantId);
    }

    public void SetTenant(string tenantId) =>
        ((IMultiTenantContextSetter)_tenantAccessor).MultiTenantContext =
            new MultiTenantContext<AppTenantInfo>(new AppTenantInfo(tenantId, tenantId));

    public TimeAttendanceDbContext CreateContext(string? dbName = null)
    {
        var options = new DbContextOptionsBuilder<TimeAttendanceDbContext>()
            .UseInMemoryDatabase(dbName ?? $"time-attendance-test-{Guid.NewGuid():N}")
            .Options;

        var settings = Options.Create(new DatabaseOptions());
        var environment = Substitute.For<IHostEnvironment>();
        environment.EnvironmentName.Returns("Development");

        return new TimeAttendanceDbContext(_tenantAccessor, options, settings, environment);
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

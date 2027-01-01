using Finbuckle.MultiTenant;
using Finbuckle.MultiTenant.Abstractions;
using FSH.Framework.Shared.Multitenancy;
using FSH.Framework.Shared.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata;
using Microsoft.EntityFrameworkCore.Storage.ValueConversion;
using Microsoft.Extensions.FileProviders;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Options;
using Shouldly;
using Villsource.BuzMag.Leave.Contracts.Constants;
using Villsource.BuzMag.Leave.Data;
using Villsource.BuzMag.Leave.Domain.Identifiers;
using Villsource.BuzMag.Leave.Domain.LeaveBalances;
using Villsource.BuzMag.Leave.Domain.LeavePolicies;
using Villsource.BuzMag.Leave.Domain.LeaveTypes;
using Villsource.BuzMag.Leave.Domain.Requests;
using Villsource.BuzMag.Leave.Domain.ValueObjects;
using Villsource.BuzMag.Leave.Domain.Workflows;
using Villsource.BuzMag.Leave.Features.v1.Shared;
using Villsource.Tool.UniqueKey;
using Xunit;

namespace Villsource.BuzMag.Leave.Tests.Data;

public sealed class LeaveDbContextVogenMappingTests
{
    [Fact]
    public void Model_Maps_LeaveType_And_LeavePolicy_Vogen_Columns_To_Existing_Schema()
    {
        using LeaveDbContext db = CreateDbContext();

        IEntityType leaveType = db.Model.FindEntityType(typeof(LeaveType)).ShouldNotBeNull();
        AssertUuid(leaveType, nameof(LeaveType.Id), LeaveTypeId.NewV7());
        AssertVarchar(leaveType, nameof(LeaveType.ReferenceId), VillsourceId.KeySizes, LeaveTypeRefId.Next());
        AssertVarchar(leaveType, nameof(LeaveType.Code), 50, LeaveCode.From("ANNUAL"));

        IEntityType policy = db.Model.FindEntityType(typeof(LeavePolicy)).ShouldNotBeNull();
        AssertUuid(policy, nameof(LeavePolicy.Id), LeavePolicyId.NewV7());
        AssertVarchar(policy, nameof(LeavePolicy.ReferenceId), VillsourceId.KeySizes, LeavePolicyRefId.Next());
        AssertVarchar(policy, nameof(LeavePolicy.Code), 50, LeaveCode.From("ANNUAL-STD"));
        AssertDecimal(policy, nameof(LeavePolicy.MaxCarryOverDays), LeaveUnits.From(5m));
    }

    [Fact]
    public void Model_Maps_Balance_Request_And_Workflow_Vogen_Columns_To_Existing_Schema()
    {
        using LeaveDbContext db = CreateDbContext();

        IEntityType balance = db.Model.FindEntityType(typeof(LeaveBalance)).ShouldNotBeNull();
        AssertUuid(balance, nameof(LeaveBalance.Id), LeaveBalanceId.NewV7());
        AssertVarchar(balance, nameof(LeaveBalance.ReferenceId), VillsourceId.KeySizes, LeaveBalanceRefId.Next());
        AssertVarchar(balance, nameof(LeaveBalance.EmployeeRefId), 64, EmployeeRefId.From("EMP-1"));
        AssertDecimal(balance, nameof(LeaveBalance.Entitled), SignedLeaveUnits.From(10m));

        IEntityType request = db.Model.FindEntityType(typeof(LeaveRequest)).ShouldNotBeNull();
        AssertUuid(request, nameof(LeaveRequest.Id), LeaveRequestId.NewV7());
        AssertVarchar(request, nameof(LeaveRequest.ReferenceId), VillsourceId.KeySizes, LeaveRequestRefId.Next());
        AssertVarchar(request, nameof(LeaveRequest.RequestNo), 64, LeaveRequestNo.Generate(new DateOnly(2027, 1, 1)));
        AssertVarchar(request, nameof(LeaveRequest.CurrentWorkflowInstanceId), 128, WorkflowInstanceKey.From("wf-1"));

        IEntityType binding = db.Model.FindEntityType(typeof(LeaveWorkflowBinding)).ShouldNotBeNull();
        AssertVarchar(binding, nameof(LeaveWorkflowBinding.TriggerKey), 100, WorkflowTriggerKey.Default);
        AssertVarchar(binding, nameof(LeaveWorkflowBinding.WorkflowDefinitionId), 128, WorkflowDefinitionKey.From("wf-def"));
        AssertVarchar(binding, nameof(LeaveWorkflowBinding.BranchRefId), 64, BranchRefId.From("BR-1"));
    }

    [Fact]
    public void Queries_Using_Vogen_Values_Translate_To_PostgreSql_Without_Client_Eval()
    {
        using LeaveDbContext db = CreateDbContext();

        LeaveTypeRefId refId = LeaveTypeRefId.Next();
        string byRefSql = db.LeaveTypes.AsNoTracking().Where(x => x.ReferenceId == refId).ToQueryString();
        byRefSql.ShouldContain("\"ReferenceId\" =");

        LeaveTypeId[] ids = [LeaveTypeId.NewV7(), LeaveTypeId.NewV7()];
        string containsSql = db.LeaveTypes.AsNoTracking().Where(x => ids.Contains(x.Id)).ToQueryString();
        containsSql.ShouldContain("\"Id\"");

        string joinSql = (
            from day in db.LeaveRequestDays.AsNoTracking()
            join req in db.LeaveRequests.AsNoTracking() on day.LeaveRequestId equals req.Id
            where req.Status == LeaveRequestStatus.Submitted
            select new { req.RequestNo, day.LeaveDate }).ToQueryString();
        joinSql.ShouldContain("INNER JOIN");

        string ilikeTypeSql = db.LeaveTypes.AsNoTracking().ApplyKeywordFilter(db, "ann").ToQueryString();
        ilikeTypeSql.ShouldContain("ILIKE");

        string ilikePolicySql = db.LeavePolicies.AsNoTracking().ApplyKeywordFilter(db, "std").ToQueryString();
        ilikePolicySql.ShouldContain("ILIKE");
    }

    private static void AssertUuid<T>(IEntityType entityType, string propName, T sample) where T : struct
    {
        IProperty prop = entityType.FindProperty(propName).ShouldNotBeNull();
        prop.GetColumnType().ShouldBe("uuid");
        AssertRoundTrip(prop, sample, typeof(Guid));
    }

    private static void AssertVarchar<T>(IEntityType entityType, string propName, int maxLength, T sample) where T : struct
    {
        IProperty prop = entityType.FindProperty(propName).ShouldNotBeNull();
        prop.GetMaxLength().ShouldBe(maxLength);
        prop.GetColumnType().ShouldBe($"character varying({maxLength})");
        AssertRoundTrip(prop, sample, typeof(string));
    }

    private static void AssertDecimal<T>(IEntityType entityType, string propName, T sample) where T : struct
    {
        IProperty prop = entityType.FindProperty(propName).ShouldNotBeNull();
        prop.GetPrecision().ShouldBe(10);
        prop.GetScale().ShouldBe(4);
        AssertRoundTrip(prop, sample, typeof(decimal));
    }

    private static void AssertRoundTrip<T>(IProperty prop, T sample, Type providerType) where T : struct
    {
        ValueConverter converter = prop.GetValueConverter().ShouldNotBeNull();
        converter.ModelClrType.ShouldBe(typeof(T));
        converter.ProviderClrType.ShouldBe(providerType);
        object providerVal = converter.ConvertToProvider(sample).ShouldNotBeNull();
        providerVal.ShouldBeOfType(providerType);
        converter.ConvertFromProvider(providerVal).ShouldBe(sample);
    }

    private static LeaveDbContext CreateDbContext()
    {
        DbContextOptions<LeaveDbContext> options = new DbContextOptionsBuilder<LeaveDbContext>()
            .UseNpgsql("Host=localhost;Database=buzmag_unit_test;Username=postgres;Password=postgres")
            .Options;

        IMultiTenantContextAccessor<AppTenantInfo> tenantAccessor = new TestTenantAccessor(
            new MultiTenantContext<AppTenantInfo>(new AppTenantInfo
            {
                Id = "root",
                Identifier = "root",
                Name = "Root"
            }));

        IOptions<DatabaseOptions> dbOptions = Options.Create(new DatabaseOptions
        {
            Provider = DbProviders.PostgreSQL,
            ConnectionString = "Host=localhost;Database=buzmag_unit_test;Username=postgres;Password=postgres"
        });

        return new LeaveDbContext(tenantAccessor, options, dbOptions, new TestHostEnvironment());
    }

    private sealed class TestTenantAccessor(IMultiTenantContext<AppTenantInfo> context)
        : IMultiTenantContextAccessor<AppTenantInfo>
    {
        public IMultiTenantContext<AppTenantInfo> MultiTenantContext => context;
        IMultiTenantContext IMultiTenantContextAccessor.MultiTenantContext => context;
    }

    private sealed class TestHostEnvironment : IHostEnvironment
    {
        public string EnvironmentName { get; set; } = Environments.Development;
        public string ApplicationName { get; set; } = "Leave.Tests";
        public string ContentRootPath { get; set; } = AppContext.BaseDirectory;
        public IFileProvider ContentRootFileProvider { get; set; } = new NullFileProvider();
    }
}

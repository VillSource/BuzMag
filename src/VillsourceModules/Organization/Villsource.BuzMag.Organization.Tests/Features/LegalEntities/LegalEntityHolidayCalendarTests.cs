using Finbuckle.MultiTenant;
using Finbuckle.MultiTenant.Abstractions;
using FSH.Framework.Shared.Multitenancy;
using FSH.Framework.Shared.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Options;
using NSubstitute;
using Villsource.BuzMag.Organization.Contracts.v1.LegalEntities.Commands;
using Villsource.BuzMag.Organization.Contracts.v1.LegalEntities.Queries;
using Villsource.BuzMag.Organization.Data;
using Villsource.BuzMag.Organization.Domain.LegalEntities;
using Villsource.BuzMag.Organization.Features.v1.LegalEntities;

namespace Villsource.BuzMag.Organization.Tests.Features.LegalEntities;

public sealed class LegalEntityHolidayCalendarTests
{
    private const string TenantId = "tenant-org-holiday";
    private readonly TestTenantAccessor _tenantAccessor = new();

    [Fact]
    public void SetLegalEntityHolidayCalendar_Should_Set_Clear_And_Validate()
    {
        var le = LegalEntity.Create("ACME", "TH", "Acme Thailand", "Acme Thailand", "0105560000001", "THB");
        const string calendarRefId = "hc-ref-01";

        le.HolidayCalendarRefId.ShouldBeNull();

        le.SetHolidayCalendar($" {calendarRefId} ");
        le.HolidayCalendarRefId.ShouldBe(calendarRefId);

        le.SetHolidayCalendar(null);
        le.HolidayCalendarRefId.ShouldBeNull();

        var validator = new SetLegalEntityHolidayCalendarCommandValidator();
        validator.Validate(new SetLegalEntityHolidayCalendarCommand(le.ReferenceId, calendarRefId)).IsValid.ShouldBeTrue();
        validator.Validate(new SetLegalEntityHolidayCalendarCommand(le.ReferenceId, null)).IsValid.ShouldBeTrue();
        validator.Validate(new SetLegalEntityHolidayCalendarCommand(string.Empty, calendarRefId)).IsValid.ShouldBeFalse();
    }

    [Fact]
    public void SetTaxBranchHolidayCalendar_Should_Set_Clear_And_Validate()
    {
        var le = LegalEntity.Create("ACME", "TH", "Acme Thailand", "Acme Thailand", "0105560000001", "THB");
        var branch = le.AddBranch("00001", "Chiang Mai", "Chiang Mai Branch", new());
        const string calendarRefId = "hc-ref-01";

        branch.HolidayCalendarRefId.ShouldBeNull();

        le.SetBranchHolidayCalendar(branch.ReferenceId, $" {calendarRefId} ");
        branch.HolidayCalendarRefId.ShouldBe(calendarRefId);

        le.SetBranchHolidayCalendar(branch.ReferenceId, null);
        branch.HolidayCalendarRefId.ShouldBeNull();

        var validator = new SetTaxBranchHolidayCalendarCommandValidator();
        validator.Validate(new SetTaxBranchHolidayCalendarCommand(le.ReferenceId, branch.ReferenceId, calendarRefId)).IsValid.ShouldBeTrue();
        validator.Validate(new SetTaxBranchHolidayCalendarCommand(le.ReferenceId, branch.ReferenceId, null)).IsValid.ShouldBeTrue();
        validator.Validate(new SetTaxBranchHolidayCalendarCommand(string.Empty, branch.ReferenceId, calendarRefId)).IsValid.ShouldBeFalse();
        validator.Validate(new SetTaxBranchHolidayCalendarCommand(le.ReferenceId, string.Empty, calendarRefId)).IsValid.ShouldBeFalse();
    }

    [Fact]
    public async Task ResolveOrganizationHolidayCalendar_Should_Respect_Branch_Override_And_Fallback()
    {
        await using var db = CreateContext();
        SetTenant(TenantId);

        const string companyCalendarRefId = "hc-comp-01";
        const string branchCalendarRefId = "hc-br-01";

        var le = LegalEntity.Create("ACME", "TH", "Acme Thailand", "Acme Thailand", "0105560000001", "THB");
        le.SetHolidayCalendar(companyCalendarRefId);

        var overrideBranch = le.AddBranch("00001", "Branch Override", "Branch Override", new());
        le.SetBranchHolidayCalendar(overrideBranch.ReferenceId, branchCalendarRefId);

        var fallbackBranch = le.AddBranch("00002", "Branch Fallback", "Branch Fallback", new());

        db.LegalEntities.Add(le);
        await db.SaveChangesAsync();
        db.ChangeTracker.Clear();

        var handler = new ResolveOrganizationHolidayCalendarQueryHandler(db);

        // Branch overrides company
        var overrideResult = await handler.Handle(
            new ResolveOrganizationHolidayCalendarQuery(le.ReferenceId, overrideBranch.ReferenceId),
            CancellationToken.None);

        overrideResult.EffectiveHolidayCalendarRefId.ShouldBe(branchCalendarRefId);
        overrideResult.BranchHolidayCalendarRefId.ShouldBe(branchCalendarRefId);
        overrideResult.LegalEntityHolidayCalendarRefId.ShouldBe(companyCalendarRefId);
        overrideResult.TaxBranchRefId.ShouldBe(overrideBranch.ReferenceId);
        overrideResult.LegalEntityRefId.ShouldBe(le.ReferenceId);

        // Branch with null calendar falls back to company
        var fallbackResult = await handler.Handle(
            new ResolveOrganizationHolidayCalendarQuery(le.ReferenceId, fallbackBranch.ReferenceId),
            CancellationToken.None);

        fallbackResult.EffectiveHolidayCalendarRefId.ShouldBe(companyCalendarRefId);
        fallbackResult.BranchHolidayCalendarRefId.ShouldBeNull();
        fallbackResult.LegalEntityHolidayCalendarRefId.ShouldBe(companyCalendarRefId);
        fallbackResult.TaxBranchRefId.ShouldBe(fallbackBranch.ReferenceId);
        fallbackResult.LegalEntityRefId.ShouldBe(le.ReferenceId);

        // No branch returns company
        var companyOnlyResult = await handler.Handle(
            new ResolveOrganizationHolidayCalendarQuery(le.ReferenceId),
            CancellationToken.None);

        companyOnlyResult.EffectiveHolidayCalendarRefId.ShouldBe(companyCalendarRefId);
        companyOnlyResult.BranchHolidayCalendarRefId.ShouldBeNull();
        companyOnlyResult.LegalEntityHolidayCalendarRefId.ShouldBe(companyCalendarRefId);
        companyOnlyResult.TaxBranchRefId.ShouldBeNull();
        companyOnlyResult.LegalEntityRefId.ShouldBe(le.ReferenceId);

        // Unknown legal entity returns all nulls
        var unknownResult = await handler.Handle(
            new ResolveOrganizationHolidayCalendarQuery("unknown-ref", overrideBranch.ReferenceId),
            CancellationToken.None);

        unknownResult.EffectiveHolidayCalendarRefId.ShouldBeNull();
        unknownResult.BranchHolidayCalendarRefId.ShouldBeNull();
        unknownResult.LegalEntityHolidayCalendarRefId.ShouldBeNull();
        unknownResult.TaxBranchRefId.ShouldBeNull();
        unknownResult.LegalEntityRefId.ShouldBeNull();
    }

    private OrganizationDbContext CreateContext()
    {
        var options = new DbContextOptionsBuilder<OrganizationDbContext>()
            .UseInMemoryDatabase($"org-holiday-{Guid.NewGuid():N}")
            .Options;

        var settings = Microsoft.Extensions.Options.Options.Create(new DatabaseOptions());
        var environment = Substitute.For<IHostEnvironment>();
        environment.EnvironmentName.Returns("Development");

        return new OrganizationDbContext(_tenantAccessor, options, settings, environment);
    }

    private void SetTenant(string tenantId) =>
        ((IMultiTenantContextSetter)_tenantAccessor).MultiTenantContext =
            new MultiTenantContext<AppTenantInfo>(new AppTenantInfo(tenantId, tenantId));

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

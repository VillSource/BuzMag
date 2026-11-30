using Finbuckle.MultiTenant;
using Finbuckle.MultiTenant.Abstractions;
using FSH.Framework.Shared.Multitenancy;
using FSH.Framework.Shared.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Hosting;
using NSubstitute;
using Villsource.FSH.Modules.Organization.Contracts.Constants;
using Villsource.FSH.Modules.Organization.Contracts.v1.LookupOptions.Queries;
using Villsource.FSH.Modules.Organization.Data;
using Villsource.FSH.Modules.Organization.Domain.CostCenters;
using Villsource.FSH.Modules.Organization.Domain.DocumentTypes;
using Villsource.FSH.Modules.Organization.Domain.JobFamilies;
using Villsource.FSH.Modules.Organization.Domain.JobGrades;
using Villsource.FSH.Modules.Organization.Domain.Jobs;
using Villsource.FSH.Modules.Organization.Domain.LegalEntities;
using Villsource.FSH.Modules.Organization.Domain.OrganizationUnits;
using Villsource.FSH.Modules.Organization.Domain.OrganizationUnitTypes;
using Villsource.FSH.Modules.Organization.Domain.Positions;
using Villsource.FSH.Modules.Organization.Features.v1.LookupOptions.Queries;

namespace Villsource.FSH.Modules.Organization.Tests.Features.Options;

public sealed class OrganizationLookupOptionsTests
{
    private const string TenantId = "tenant-lookup";
    private readonly TestTenantAccessor _tenantAccessor = new();

    [Fact]
    public async Task OrganizationUnitTypeHandler_Should_Paginate_And_Search_By_Name()
    {
        await using var db = CreateContext();
        await SeedAsync(db);
        var handler = new GetOrganizationUnitTypeLookupOptionsQueryHandler(db);

        var page1 = await handler.Handle(new GetOrganizationUnitTypeLookupOptionsQuery
        {
            PageNumber = 1,
            PageSize = 1
        }, CancellationToken.None);

        page1.TotalCount.ShouldBe(2);
        page1.TotalPages.ShouldBe(2);
        page1.HasNext.ShouldBeTrue();
        page1.Items.Count.ShouldBe(1);
        page1.Items.First().Label.ShouldBe("Department");
        page1.Items.First().Disable.ShouldBeFalse();

        var filtered = await handler.Handle(new GetOrganizationUnitTypeLookupOptionsQuery
        {
            Keyword = "Squad"
        }, CancellationToken.None);

        filtered.TotalCount.ShouldBe(1);
        var item = filtered.Items.Single();
        item.Label.ShouldBe("Squad");
        item.Disable.ShouldBeTrue();
        item.Metadata["code"].ShouldBe("TEAM");
        item.Metadata["hierarchyLevel"].ShouldBe(2);
    }

    [Fact]
    public async Task JobGrades_JobFamilies_And_DocumentTypes_Handlers_Should_Work()
    {
        await using var db = CreateContext();
        var data = await SeedAsync(db);

        var grades = await new GetJobGradeLookupOptionsQueryHandler(db).Handle(
            new GetJobGradeLookupOptionsQuery { Keyword = "Executive" },
            CancellationToken.None);
        grades.TotalCount.ShouldBe(1);
        var execGrade = grades.Items.Single();
        execGrade.Value.ShouldBe(data.GradeExec.ReferenceId);
        execGrade.Metadata["jobLevelCategory"].ShouldBe(JobLevelCategory.Executive.Key);

        var families = await new GetJobFamilyLookupOptionsQueryHandler(db).Handle(
            new GetJobFamilyLookupOptionsQuery { Keyword = "Engineering" },
            CancellationToken.None);
        families.TotalCount.ShouldBe(1);
        families.Items.Single().Value.ShouldBe(data.FamilyEng.ReferenceId);

        var docTypes = await new GetDocumentTypeLookupOptionsQueryHandler(db).Handle(
            new GetDocumentTypeLookupOptionsQuery { Keyword = "Expense" },
            CancellationToken.None);
        docTypes.TotalCount.ShouldBe(1);
        var doc = docTypes.Items.Single();
        doc.Value.ShouldBe("EXP_CLAIM");
        doc.Label.ShouldBe("Expense Claim");
        doc.Disable.ShouldBeFalse();
        doc.Metadata["moduleName"].ShouldBe("Finance");
    }

    [Fact]
    public async Task PositionHandler_Should_Filter_By_OrgUnitRefId_And_Search_By_Name()
    {
        await using var db = CreateContext();
        var data = await SeedAsync(db);
        var handler = new GetPositionLookupOptionsQueryHandler(db);

        var byOu = await handler.Handle(new GetPositionLookupOptionsQuery
        {
            OrgUnitRefId = data.OuEng.ReferenceId
        }, CancellationToken.None);

        byOu.TotalCount.ShouldBe(2);
        byOu.Items.Select(x => x.Value).ShouldContain(data.PosEngLead.ReferenceId);
        byOu.Items.Select(x => x.Value).ShouldContain(data.PosEngInactive.ReferenceId);
        byOu.Items.Single(x => x.Value == data.PosEngInactive.ReferenceId).Disable.ShouldBeTrue();

        var searched = await handler.Handle(new GetPositionLookupOptionsQuery
        {
            OrgUnitRefId = data.OuEng.ReferenceId,
            Keyword = "Tech Lead"
        }, CancellationToken.None);

        searched.TotalCount.ShouldBe(1);
        searched.Items.Single().Value.ShouldBe(data.PosEngLead.ReferenceId);
        searched.Items.Single().Metadata["orgUnitRefId"].ShouldBe(data.OuEng.ReferenceId);
    }

    [Fact]
    public async Task JobHandler_Should_Filter_By_Family_And_Grade_Optionally()
    {
        await using var db = CreateContext();
        var data = await SeedAsync(db);
        var handler = new GetJobLookupOptionsQueryHandler(db);

        var byFamily = await handler.Handle(new GetJobLookupOptionsQuery
        {
            JobFamilyRefId = data.FamilyEng.ReferenceId
        }, CancellationToken.None);
        byFamily.TotalCount.ShouldBe(2);

        var byFamilyAndGrade = await handler.Handle(new GetJobLookupOptionsQuery
        {
            JobFamilyRefId = data.FamilyEng.ReferenceId,
            JobGradeRefId = data.GradeStaff.ReferenceId
        }, CancellationToken.None);
        byFamilyAndGrade.TotalCount.ShouldBe(1);
        byFamilyAndGrade.Items.Single().Value.ShouldBe(data.JobSwe.ReferenceId);
        byFamilyAndGrade.Items.Single().Metadata["defaultJobGradeRefId"].ShouldBe(data.GradeStaff.ReferenceId);
    }

    [Fact]
    public async Task CostCenterHandler_Should_Filter_By_LegalEntity_And_FunctionType()
    {
        await using var db = CreateContext();
        var data = await SeedAsync(db);
        var handler = new GetCostCenterLookupOptionsQueryHandler(db);

        var byLe = await handler.Handle(new GetCostCenterLookupOptionsQuery
        {
            LegalEntityRefId = data.LeAlpha.ReferenceId
        }, CancellationToken.None);
        byLe.TotalCount.ShouldBe(2);

        var byLeAndFunction = await handler.Handle(new GetCostCenterLookupOptionsQuery
        {
            LegalEntityRefId = data.LeAlpha.ReferenceId,
            FunctionType = CostCenterFunctionType.ResearchAndDevelopment.Key
        }, CancellationToken.None);
        byLeAndFunction.TotalCount.ShouldBe(1);
        var item = byLeAndFunction.Items.Single();
        item.Value.ShouldBe(data.CcAlphaRnd.ReferenceId);
        item.Metadata["functionType"].ShouldBe(CostCenterFunctionType.ResearchAndDevelopment.Key);
        item.Metadata["legalEntityRefId"].ShouldBe(data.LeAlpha.ReferenceId);
    }

    [Fact]
    public async Task OrganizationUnit_And_LegalEntity_Handlers_Should_Work()
    {
        await using var db = CreateContext();
        var data = await SeedAsync(db);

        var ous = await new GetOrganizationUnitLookupOptionsQueryHandler(db).Handle(
            new GetOrganizationUnitLookupOptionsQuery { LegalEntityRefId = data.LeBeta.ReferenceId },
            CancellationToken.None);
        ous.TotalCount.ShouldBe(1);
        ous.Items.Single().Value.ShouldBe(data.OuSalesBeta.ReferenceId);

        var entities = await new GetLegalEntityLookupOptionsQueryHandler(db).Handle(
            new GetLegalEntityLookupOptionsQuery { Keyword = "Alpha" },
            CancellationToken.None);
        entities.TotalCount.ShouldBe(1);
        var le = entities.Items.Single();
        le.Value.ShouldBe(data.LeAlpha.ReferenceId);
        le.Label.ShouldBe("Alpha Holdings Co., Ltd.");
        le.Disable.ShouldBeFalse();
        le.Metadata["baseCurrency"].ShouldBe("THB");
    }

    [Fact]
    public void Validators_Should_Validate_Pagination_And_Filters()
    {
        new GetPositionLookupOptionsQueryValidator()
            .Validate(new GetPositionLookupOptionsQuery { PageNumber = 1, PageSize = 20 }).IsValid.ShouldBeTrue();
        new GetPositionLookupOptionsQueryValidator()
            .Validate(new GetPositionLookupOptionsQuery { PageNumber = 0 }).IsValid.ShouldBeFalse();
        new GetPositionLookupOptionsQueryValidator()
            .Validate(new GetPositionLookupOptionsQuery { PageSize = 101 }).IsValid.ShouldBeFalse();

        new GetCostCenterLookupOptionsQueryValidator()
            .Validate(new GetCostCenterLookupOptionsQuery { FunctionType = "RESEARCH_AND_DEVELOPMENT" }).IsValid.ShouldBeTrue();
        new GetCostCenterLookupOptionsQueryValidator()
            .Validate(new GetCostCenterLookupOptionsQuery { FunctionType = "BAD_FN" }).IsValid.ShouldBeFalse();
    }

    private OrganizationDbContext CreateContext()
    {
        var options = new DbContextOptionsBuilder<OrganizationDbContext>()
            .UseInMemoryDatabase($"org-lookup-{Guid.NewGuid():N}")
            .Options;

        var settings = Microsoft.Extensions.Options.Options.Create(new DatabaseOptions());
        var environment = Substitute.For<IHostEnvironment>();
        environment.EnvironmentName.Returns("Development");

        return new OrganizationDbContext(_tenantAccessor, options, settings, environment);
    }

    private void SetTenant(string tenantId) =>
        ((IMultiTenantContextSetter)_tenantAccessor).MultiTenantContext =
            new MultiTenantContext<AppTenantInfo>(new AppTenantInfo(tenantId, tenantId));

    private async Task<SeedData> SeedAsync(OrganizationDbContext db)
    {
        SetTenant(TenantId);

        var leAlpha = LegalEntity.Create(
            "ALPHA", "TH", "Alpha Holdings Co., Ltd.", "Alpha Holdings Co., Ltd.",
            "0105560000011", "THB", profile: new CompanyProfile { TradeName = "Alpha" });
        var leBeta = LegalEntity.Create(
            "BETA", "TH", "Beta Tech Co., Ltd.", "Beta Tech Co., Ltd.",
            "0105560000022", "THB", profile: new CompanyProfile { TradeName = "Beta" });

        var ouTypeDept = OrganizationUnitType.Create("DEPT", "Department", "Department", 1);
        var ouTypeTeam = OrganizationUnitType.Create("TEAM", "Squad", "Squad", 2, isActive: false);

        var gradeStaff = JobGrade.Create("L2", "Specialist", "Specialist", 10, jobLevelCategory: JobLevelCategory.Operational);
        var gradeExec = JobGrade.Create("E1", "Executive", "Executive", 90, jobLevelCategory: JobLevelCategory.Executive);

        var familyEng = JobFamily.Create("ENG", "Engineering", "Engineering");
        var familyFin = JobFamily.Create("FIN", "Finance", "Finance");

        var jobSwe = Job.Create("SWE", "Software Engineer", "Software Engineer", gradeStaff.Id, familyEng.Id);
        var jobCto = Job.Create("CTO", "Chief Technology Officer", "CTO", gradeExec.Id, familyEng.Id);
        var jobAcc = Job.Create("ACC", "Accountant", "Accountant", gradeStaff.Id, familyFin.Id);

        var ouEng = OrganizationUnit.Create("OU-ENG", "Engineering Dept", "Engineering Dept", ouTypeDept.Id, legalEntityId: leAlpha.Id);
        var ouSalesBeta = OrganizationUnit.Create("OU-SALES", "Beta Sales Dept", "Beta Sales Dept", ouTypeDept.Id, legalEntityId: leBeta.Id);

        var ccAlphaRnd = CostCenter.Create(leAlpha.Id, "CC-RND", "R&D Center", "R&D Center", CostCenterFunctionType.ResearchAndDevelopment);
        var ccAlphaAdmin = CostCenter.Create(leAlpha.Id, "CC-ADM", "Admin Center", "Admin Center", CostCenterFunctionType.Administrative);
        var ccBetaSales = CostCenter.Create(leBeta.Id, "CC-SLS", "Sales Center", "Sales Center", CostCenterFunctionType.SellingAndDistribution);

        var posEngLead = Position.Create(leAlpha.Id, ouEng.Id, jobCto.Id, gradeExec.Id, "POS-LEAD", "Tech Lead", "Tech Lead", isPrimaryLeadership: true);
        var posEngInactive = Position.Create(leAlpha.Id, ouEng.Id, jobSwe.Id, gradeStaff.Id, "POS-OLD", "Legacy Engineer", "Legacy Engineer", isActive: false);
        var posBetaRep = Position.Create(leBeta.Id, ouSalesBeta.Id, jobAcc.Id, gradeStaff.Id, "POS-BETA", "Beta Rep", "Beta Rep");

        var docLeave = DocumentType.Create("LEAVE_REQ", "Leave Request", "HumanResource", "Leave document");
        var docExpense = DocumentType.Create("EXP_CLAIM", "Expense Claim", "Finance", "Expense reimbursement");

        db.LegalEntities.AddRange(leAlpha, leBeta);
        db.OrganizationUnitTypes.AddRange(ouTypeDept, ouTypeTeam);
        db.JobGrades.AddRange(gradeStaff, gradeExec);
        db.JobFamilies.AddRange(familyEng, familyFin);
        db.Jobs.AddRange(jobSwe, jobCto, jobAcc);
        db.OrganizationUnits.AddRange(ouEng, ouSalesBeta);
        db.CostCenters.AddRange(ccAlphaRnd, ccAlphaAdmin, ccBetaSales);
        db.Positions.AddRange(posEngLead, posEngInactive, posBetaRep);
        db.DocumentTypes.AddRange(docLeave, docExpense);

        await db.SaveChangesAsync();
        db.ChangeTracker.Clear();

        return new SeedData(
            leAlpha,
            leBeta,
            gradeStaff,
            gradeExec,
            familyEng,
            jobSwe,
            ouEng,
            ouSalesBeta,
            ccAlphaRnd,
            posEngLead,
            posEngInactive);
    }

    private sealed record SeedData(
        LegalEntity LeAlpha,
        LegalEntity LeBeta,
        JobGrade GradeStaff,
        JobGrade GradeExec,
        JobFamily FamilyEng,
        Job JobSwe,
        OrganizationUnit OuEng,
        OrganizationUnit OuSalesBeta,
        CostCenter CcAlphaRnd,
        Position PosEngLead,
        Position PosEngInactive);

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

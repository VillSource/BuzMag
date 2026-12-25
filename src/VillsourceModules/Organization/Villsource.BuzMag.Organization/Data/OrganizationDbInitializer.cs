using FSH.Framework.Core.Domain;
using FSH.Framework.Persistence;
using FSH.Modules.Identity.Contracts.Services;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Villsource.BuzMag.MasterData.Contracts.Constants;
using Villsource.BuzMag.Organization.Contracts.Constants;
using Villsource.BuzMag.Organization.Domain.CostCenters;
using Villsource.BuzMag.Organization.Domain.JobFamilies;
using Villsource.BuzMag.Organization.Domain.JobGrades;
using Villsource.BuzMag.Organization.Domain.Jobs;
using Villsource.BuzMag.Organization.Domain.LegalEntities;
using Villsource.BuzMag.Organization.Domain.OrganizationUnits;
using Villsource.BuzMag.Organization.Domain.OrganizationUnitTypes;
using Villsource.BuzMag.Organization.Domain.PositionDelegations;
using Villsource.BuzMag.Organization.Domain.Positions;
using Villsource.ObjectValue;

namespace Villsource.BuzMag.Organization.Data;

public sealed partial class OrganizationDbInitializer(
    OrganizationDbContext dbContext,
    ICurrentUserService currentUserService,
    ILogger<OrganizationDbInitializer> logger) : IDbInitializer
{
    public async Task MigrateAsync(CancellationToken cancellationToken)
    {
        if ((await dbContext.Database.GetPendingMigrationsAsync(cancellationToken).ConfigureAwait(false)).Any())
        {
            await dbContext.Database.MigrateAsync(cancellationToken).ConfigureAwait(false);
            LogMigrationsApplied();
        }
    }

    public async Task SeedAsync(CancellationToken cancellationToken)
    {
        var tenant = ResolveTenantIdentifier();
        LogSeedingStarted(tenant);

        await SeedLegalEntitiesAsync(cancellationToken).ConfigureAwait(false);
        await SeedJobFamiliesAsync(cancellationToken).ConfigureAwait(false);
        await SeedJobGradesAsync(cancellationToken).ConfigureAwait(false);
        await SeedJobsAsync(cancellationToken).ConfigureAwait(false);
        await SeedOrganizationUnitTypesAsync(cancellationToken).ConfigureAwait(false);
        await SeedOrganizationUnitsAsync(cancellationToken).ConfigureAwait(false);
        await SeedCostCentersAsync(cancellationToken).ConfigureAwait(false);
        await SeedPositionsAndLeadershipAsync(cancellationToken).ConfigureAwait(false);
        await SeedPositionDelegationsAsync(cancellationToken).ConfigureAwait(false);
    }

    private string ResolveTenantIdentifier()
    {
        var tenant = currentUserService.GetTenant();
        if (!string.IsNullOrWhiteSpace(tenant))
        {
            return tenant.Trim();
        }

        return dbContext.TenantInfo?.Identifier
            ?? dbContext.TenantInfo?.Id
            ?? "DEFAULT";
    }

    private async Task SaveSeedChangesAsync(CancellationToken cancellationToken)
    {
        foreach (var entry in dbContext.ChangeTracker.Entries<IHasDomainEvents>())
        {
            entry.Entity.ClearDomainEvents();
        }

        await dbContext.SaveChangesAsync(cancellationToken).ConfigureAwait(false);
    }

    private async Task SeedLegalEntitiesAsync(CancellationToken cancellationToken)
    {
        if (await dbContext.LegalEntities.AnyAsync(cancellationToken).ConfigureAwait(false))
        {
            return;
        }

        // 1. Villsource (Holding Company)
        var villsource = LegalEntity.Create(
            code: "VILLSOURCE",
            countryCode: "TH",
            legalName: "บริษัท วิลล์ซอร์ส โฮลดิ้ง จำกัด",
            internationalName: "Villsource Holding Co., Ltd.",
            taxId: "0105560000011",
            baseCurrency: "THB",
            registrationNumber: "0105560000011",
            profile: new CompanyProfile
            {
                TradeName = "Villsource",
                Website = "https://villsource.example.com",
                ContactEmail = "corporate@villsource.example.com"
            },
            headOfficeAddress: new Address(),
            headOfficeBranchCode: "00000",
            headOfficeName: "สำนักงานใหญ่",
            headOfficeInternationalName: "Head Office",
            fiscalYearStartMonth: 1,
            timeZoneId: "Asia/Bangkok");

        // 2. Pandora (Software House - Child of Villsource)
        var pandora = LegalEntity.Create(
            code: "PANDORA",
            countryCode: "TH",
            legalName: "บริษัท แพนดอร่า ซอฟต์แวร์ เฮาส์ จำกัด",
            internationalName: "Pandora Software House Co., Ltd.",
            taxId: "0105562000022",
            baseCurrency: "THB",
            registrationNumber: "0105562000022",
            profile: new CompanyProfile
            {
                TradeName = "Pandora",
                Website = "https://pandora.example.com",
                ContactEmail = "hello@pandora.example.com"
            },
            headOfficeAddress: new Address(),
            headOfficeBranchCode: "00000",
            headOfficeName: "สำนักงานใหญ่",
            headOfficeInternationalName: "Head Office",
            fiscalYearStartMonth: 1,
            timeZoneId: "Asia/Bangkok");

        // 3. Zap (Restaurant - Child of Villsource)
        var zap = LegalEntity.Create(
            code: "ZAP",
            countryCode: "TH",
            legalName: "บริษัท แซ่บ เรสเทอรองต์ จำกัด",
            internationalName: "Zap Restaurant Co., Ltd.",
            taxId: "0105564000033",
            baseCurrency: "THB",
            registrationNumber: "0105564000033",
            profile: new CompanyProfile
            {
                TradeName = "Zap",
                Website = "https://zap.example.com",
                ContactEmail = "contact@zap.example.com"
            },
            headOfficeAddress: new Address(),
            headOfficeBranchCode: "00000",
            headOfficeName: "สำนักงานใหญ่",
            headOfficeInternationalName: "Head Office",
            fiscalYearStartMonth: 1,
            timeZoneId: "Asia/Bangkok");

        zap.AddBranch(
            branchCode: "00001",
            name: "สาขาสยาม",
            internationalName: "Siam Branch",
            registeredAddress: new Address(),
            isHeadOffice: false);

        // 4. BuzMag (ERP Software Tech Company - Child of Villsource)
        var buzmag = LegalEntity.Create(
            code: "BUZMAG",
            countryCode: "TH",
            legalName: "บริษัท บัซแม็ก อีอาร์พี เทค จำกัด",
            internationalName: "BuzMag ERP Tech Co., Ltd.",
            taxId: "0105566000044",
            baseCurrency: "THB",
            registrationNumber: "0105566000044",
            profile: new CompanyProfile
            {
                TradeName = "BuzMag",
                Website = "https://buzmag.example.com",
                ContactEmail = "support@buzmag.example.com"
            },
            headOfficeAddress: new Address(),
            headOfficeBranchCode: "00000",
            headOfficeName: "สำนักงานใหญ่",
            headOfficeInternationalName: "Head Office",
            fiscalYearStartMonth: 1,
            timeZoneId: "Asia/Bangkok");

        List<LegalEntity> entities = [villsource, pandora, zap, buzmag];
        await dbContext.LegalEntities.AddRangeAsync(entities, cancellationToken).ConfigureAwait(false);
        await SaveSeedChangesAsync(cancellationToken).ConfigureAwait(false);
        LogSeedLegalEntitiesSuccess(entities.Count);
    }

    private async Task SeedJobFamiliesAsync(CancellationToken cancellationToken)
    {
        if (await dbContext.JobFamilies.AnyAsync(cancellationToken).ConfigureAwait(false))
        {
            return;
        }

        List<JobFamily> jobFamilies =
        [
            JobFamily.Create("EXEC", "ผู้บริหารและจัดการทั่วไป", "Executive & General Management", "Group and subsidiary executive leadership."),
            JobFamily.Create("CORP", "การเงิน บัญชี และทรัพยากรบุคคล", "Finance, Accounting & HR", "Shared corporate finance, accounting, and people operations."),
            JobFamily.Create("ENG", "วิศวกรรมซอฟต์แวร์และสถาปัตยกรรม", "Software Engineering & Architecture", "Software development, QA, cloud infrastructure, and technical leadership."),
            JobFamily.Create("PROD", "ผลิตภัณฑ์ ออกแบบ และที่ปรึกษา ERP", "Product, Design & ERP Consulting", "Product management, UX/UI design, and ERP functional consulting."),
            JobFamily.Create("GROWTH", "การขาย การตลาด และดูแลลูกค้า", "Sales, Marketing & Customer Success", "Enterprise sales, account management, and business growth."),
            JobFamily.Create("FNB", "ปฏิบัติการร้านอาหารและครัว", "Restaurant & Culinary Operations", "Restaurant outlet management, culinary arts, and front-of-house service.")
        ];

        await dbContext.JobFamilies.AddRangeAsync(jobFamilies, cancellationToken).ConfigureAwait(false);
        await SaveSeedChangesAsync(cancellationToken).ConfigureAwait(false);
        LogSeedJobFamiliesSuccess(jobFamilies.Count);
    }

    private async Task SeedJobGradesAsync(CancellationToken cancellationToken)
    {
        if (await dbContext.JobGrades.AnyAsync(cancellationToken).ConfigureAwait(false))
        {
            return;
        }

        List<JobGrade> jobGrades =
        [
            JobGrade.Create("L1", "ระดับ L1 - ปฏิบัติการเริ่มต้น", "Level 1 - Junior / Entry", 1, "Entry-level operational and junior staff.", JobLevelCategory.Operational),
            JobGrade.Create("L2", "ระดับ L2 - ชำนาญการ", "Level 2 - Specialist / Mid", 2, "Mid-level specialist or individual contributor.", JobLevelCategory.Operational),
            JobGrade.Create("L3", "ระดับ L3 - อาวุโส", "Level 3 - Senior", 3, "Senior individual contributor or principal specialist.", JobLevelCategory.Operational),
            JobGrade.Create("L4", "ระดับ L4 - หัวหน้างาน / Lead", "Level 4 - Lead / Supervisor", 4, "Tech lead, head chef, or first-line supervisor.", JobLevelCategory.Supervisory),
            JobGrade.Create("M1", "ระดับ M1 - ผู้จัดการ", "Manager 1 - Manager", 5, "Department, product, or branch manager.", JobLevelCategory.Management),
            JobGrade.Create("M2", "ระดับ M2 - ผู้จัดการอาวุโส", "Manager 2 - Senior Manager", 6, "Senior functional or multi-team manager.", JobLevelCategory.Management),
            JobGrade.Create("D1", "ระดับ D1 - ผู้อำนวยการ", "Director 1 - Director", 7, "Division director or subsidiary managing director.", JobLevelCategory.Management),
            JobGrade.Create("E1", "ระดับ E1 - ผู้บริหารระดับสูง", "Executive 1 - C-Level", 8, "Group C-level executive leadership.", JobLevelCategory.Executive)
        ];

        await dbContext.JobGrades.AddRangeAsync(jobGrades, cancellationToken).ConfigureAwait(false);
        await SaveSeedChangesAsync(cancellationToken).ConfigureAwait(false);
        LogSeedJobGradesSuccess(jobGrades.Count);
    }

    private async Task SeedJobsAsync(CancellationToken cancellationToken)
    {
        if (await dbContext.Jobs.AnyAsync(cancellationToken).ConfigureAwait(false))
        {
            return;
        }

        var families = await dbContext.JobFamilies
            .ToDictionaryAsync(f => f.Code, StringComparer.OrdinalIgnoreCase, cancellationToken)
            .ConfigureAwait(false);

        var grades = await dbContext.JobGrades
            .ToDictionaryAsync(g => g.Code, StringComparer.OrdinalIgnoreCase, cancellationToken)
            .ConfigureAwait(false);

        var defaultGrade = grades.Values.OrderBy(g => g.RankOrder).First();

        Guid GradeId(string code) => grades.TryGetValue(code, out var grade) ? grade.Id : defaultGrade.Id;
        Guid? FamilyId(string code) => families.TryGetValue(code, out var family) ? family.Id : null;

        List<Job> jobs =
        [
            // Executive & Leadership
            Job.Create("CEO", "ประธานเจ้าหน้าที่บริหารกลุ่มบริษัท", "Group Chief Executive Officer", GradeId("E1"), FamilyId("EXEC")),
            Job.Create("CFO", "ประธานเจ้าหน้าที่ฝ่ายการเงินกลุ่มบริษัท", "Group Chief Financial Officer", GradeId("E1"), FamilyId("CORP")),
            Job.Create("CTO", "ประธานเจ้าหน้าที่ฝ่ายเทคโนโลยี", "Chief Technology Officer", GradeId("E1"), FamilyId("ENG")),
            Job.Create("MD", "กรรมการผู้จัดการ", "Managing Director", GradeId("D1"), FamilyId("EXEC")),

            // Corporate (Holding)
            Job.Create("HR-DIR", "ผู้อำนวยการฝ่ายทรัพยากรบุคคล", "HR Director", GradeId("D1"), FamilyId("CORP")),
            Job.Create("FIN-SPEC", "เจ้าหน้าที่การเงินและบัญชี", "Finance & Accounting Specialist", GradeId("L2"), FamilyId("CORP")),
            Job.Create("HR-SPEC", "เจ้าหน้าที่ทรัพยากรบุคคล", "People Operations Specialist", GradeId("L2"), FamilyId("CORP")),

            // Software & ERP Tech (Pandora & BuzMag)
            Job.Create("ENG-MGR", "ผู้จัดการฝ่ายวิศวกรรมซอฟต์แวร์", "Engineering Manager", GradeId("M1"), FamilyId("ENG")),
            Job.Create("TECH-LEAD", "หัวหน้าทีมเทคโนโลยี", "Tech Lead", GradeId("L4"), FamilyId("ENG")),
            Job.Create("SWE-SR", "วิศวกรซอฟต์แวร์อาวุโส", "Senior Software Engineer", GradeId("L3"), FamilyId("ENG")),
            Job.Create("SWE-JR", "วิศวกรซอฟต์แวร์", "Software Engineer", GradeId("L2"), FamilyId("ENG")),
            Job.Create("QA-ENG", "วิศวกรทดสอบระบบ", "QA Engineer", GradeId("L2"), FamilyId("ENG")),
            Job.Create("UX-DES", "นักออกแบบ UX/UI", "UX/UI Designer", GradeId("L2"), FamilyId("PROD")),
            Job.Create("ERP-MGR", "ผู้จัดการฝ่ายวางระบบ ERP", "ERP Implementation Manager", GradeId("M2"), FamilyId("PROD")),
            Job.Create("ERP-CONS", "ที่ปรึกษาระบบ ERP", "ERP Functional Consultant", GradeId("L3"), FamilyId("PROD")),
            Job.Create("SALES-MGR", "ผู้จัดการฝ่ายขายองค์กร", "Enterprise Sales Manager", GradeId("M1"), FamilyId("GROWTH")),
            Job.Create("AE", "ผู้ดูแลลูกค้ารายใหญ่", "Account Executive", GradeId("L2"), FamilyId("GROWTH")),

            // Restaurant Operations (Zap)
            Job.Create("OPS-DIR", "ผู้อำนวยการฝ่ายปฏิบัติการร้านอาหาร", "Restaurant Operations Director", GradeId("D1"), FamilyId("FNB")),
            Job.Create("REST-MGR", "ผู้จัดการสาขาร้านอาหาร", "Restaurant Branch Manager", GradeId("M1"), FamilyId("FNB")),
            Job.Create("HEAD-CHEF", "หัวหน้าเชฟ", "Head Chef", GradeId("L4"), FamilyId("FNB")),
            Job.Create("CHEF", "เชฟประจำครัว", "Line Chef", GradeId("L2"), FamilyId("FNB")),
            Job.Create("SERV-STAFF", "พนักงานบริการหน้าร้าน", "Service Crew", GradeId("L1"), FamilyId("FNB"))
        ];

        await dbContext.Jobs.AddRangeAsync(jobs, cancellationToken).ConfigureAwait(false);
        await SaveSeedChangesAsync(cancellationToken).ConfigureAwait(false);
        LogSeedJobsSuccess(jobs.Count);
    }

    private async Task SeedOrganizationUnitTypesAsync(CancellationToken cancellationToken)
    {
        if (await dbContext.OrganizationUnitTypes.AnyAsync(cancellationToken).ConfigureAwait(false))
        {
            return;
        }

        List<OrganizationUnitType> ouTypes =
        [
            OrganizationUnitType.Create("HOLDING", "บริษัทโฮลดิ้ง", "Holding Company", 0, "Top-level group holding company unit."),
            OrganizationUnitType.Create("COMP", "บริษัทในเครือ", "Operating Company", 1, "Subsidiary operating company root unit."),
            OrganizationUnitType.Create("DIV", "สายงาน", "Division", 2, "Functional division under a company."),
            OrganizationUnitType.Create("DEPT", "ฝ่าย / แผนก", "Department", 3, "Department under a company or division."),
            OrganizationUnitType.Create("TEAM", "ทีม / สาขา", "Team / Outlet", 4, "Operational team or restaurant outlet.")
        ];

        await dbContext.OrganizationUnitTypes.AddRangeAsync(ouTypes, cancellationToken).ConfigureAwait(false);
        await SaveSeedChangesAsync(cancellationToken).ConfigureAwait(false);
        LogSeedOuTypesSuccess(ouTypes.Count);
    }

    private async Task SeedOrganizationUnitsAsync(CancellationToken cancellationToken)
    {
        if (await dbContext.OrganizationUnits.AnyAsync(cancellationToken).ConfigureAwait(false))
        {
            return;
        }

        var legalEntities = await dbContext.LegalEntities
            .ToDictionaryAsync(l => l.Code, StringComparer.OrdinalIgnoreCase, cancellationToken)
            .ConfigureAwait(false);

        var ouTypes = await dbContext.OrganizationUnitTypes
            .ToDictionaryAsync(t => t.Code, StringComparer.OrdinalIgnoreCase, cancellationToken)
            .ConfigureAwait(false);

        var fallbackType = ouTypes.Values.OrderBy(t => t.HierarchyLevel).First();
        Guid TypeId(string code) => ouTypes.TryGetValue(code, out var t) ? t.Id : fallbackType.Id;

        var villsourceId = legalEntities["VILLSOURCE"].Id;
        var pandoraId = legalEntities["PANDORA"].Id;
        var zapId = legalEntities["ZAP"].Id;
        var buzmagId = legalEntities["BUZMAG"].Id;

        // 1. Villsource Holding
        var vsHq = OrganizationUnit.Create("VS-HQ", "สำนักงานใหญ่วิลล์ซอร์ส โฮลดิ้ง", "Villsource Holding HQ", TypeId("HOLDING"), "Group holding headquarters.", villsourceId);
        var vsFin = OrganizationUnit.Create("VS-FIN", "สายงานการเงินและบัญชีกลุ่ม", "Group Finance & Accounting", TypeId("DIV"), "Shared group finance and accounting.", villsourceId, parent: vsHq);
        var vsHr = OrganizationUnit.Create("VS-HR", "ฝ่ายทรัพยากรบุคคลกลุ่ม", "Group People & Culture", TypeId("DEPT"), "Shared group HR and talent management.", villsourceId, parent: vsHq);

        // 2. Pandora Software House
        var pdHq = OrganizationUnit.Create("PD-HQ", "แพนดอร่า ซอฟต์แวร์ เฮาส์", "Pandora Software House", TypeId("COMP"), "Custom software house subsidiary.", pandoraId);
        var pdEng = OrganizationUnit.Create("PD-ENG", "สายงานวิศวกรรมซอฟต์แวร์", "Software Engineering Division", TypeId("DIV"), "Client software delivery and engineering.", pandoraId, parent: pdHq);
        var pdBe = OrganizationUnit.Create("PD-BE", "ทีม Backend & Cloud", "Backend & Cloud Team", TypeId("TEAM"), "APIs, microservices, and cloud infrastructure.", pandoraId, parent: pdEng);
        var pdFe = OrganizationUnit.Create("PD-FE", "ทีม Frontend & Mobile", "Frontend & Mobile Team", TypeId("TEAM"), "Web and mobile application development.", pandoraId, parent: pdEng);
        var pdDes = OrganizationUnit.Create("PD-DES", "ฝ่ายออกแบบผลิตภัณฑ์และ UX/UI", "Product & UX/UI Design Dept", TypeId("DEPT"), "Product design and user experience.", pandoraId, parent: pdHq);

        // 3. Zap Restaurant
        var zapHq = OrganizationUnit.Create("ZAP-HQ", "แซ่บ เรสเทอรองต์ สำนักงานใหญ่", "Zap Restaurant HQ", TypeId("COMP"), "Restaurant group headquarters.", zapId);
        var zapOps = OrganizationUnit.Create("ZAP-OPS", "สายงานปฏิบัติการร้านอาหาร", "Store Operations Division", TypeId("DIV"), "Restaurant branch operations and culinary.", zapId, parent: zapHq);
        var zapSiam = OrganizationUnit.Create("ZAP-SIAM", "สาขาสยาม แฟลกชิป", "Zap Siam Flagship Branch", TypeId("TEAM"), "Flagship restaurant outlet at Siam.", zapId, parent: zapOps);
        var zapKitchen = OrganizationUnit.Create("ZAP-KITCHEN", "ฝ่ายครัวกลางและพัฒนาเมนู", "Central Kitchen & Culinary R&D", TypeId("DEPT"), "Central kitchen production and recipe R&D.", zapId, parent: zapOps);

        // 4. BuzMag ERP Tech
        var bmHq = OrganizationUnit.Create("BM-HQ", "บัซแม็ก อีอาร์พี เทค", "BuzMag ERP Tech", TypeId("COMP"), "Enterprise ERP software subsidiary.", buzmagId);
        var bmRd = OrganizationUnit.Create("BM-RD", "สายงานวิจัยและพัฒนา ERP", "ERP Platform R&D Division", TypeId("DIV"), "Core ERP product engineering.", buzmagId, parent: bmHq);
        var bmCore = OrganizationUnit.Create("BM-CORE", "ทีม Core ERP & Accounting Engine", "Core ERP & Accounting Team", TypeId("TEAM"), "Core ERP modules and financial engine.", buzmagId, parent: bmRd);
        var bmImp = OrganizationUnit.Create("BM-IMP", "ฝ่ายวางระบบและที่ปรึกษา ERP", "ERP Implementation & Consulting Dept", TypeId("DEPT"), "Enterprise onboarding and functional consulting.", buzmagId, parent: bmHq);
        var bmSales = OrganizationUnit.Create("BM-SALES", "ฝ่ายขายและการเติบโตองค์กร", "Enterprise Sales & Growth Dept", TypeId("DEPT"), "B2B SaaS sales and account management.", buzmagId, parent: bmHq);

        List<OrganizationUnit> units =
        [
            vsHq, vsFin, vsHr,
            pdHq, pdEng, pdBe, pdFe, pdDes,
            zapHq, zapOps, zapSiam, zapKitchen,
            bmHq, bmRd, bmCore, bmImp, bmSales
        ];

        await dbContext.OrganizationUnits.AddRangeAsync(units, cancellationToken).ConfigureAwait(false);
        await SaveSeedChangesAsync(cancellationToken).ConfigureAwait(false);
        LogSeedOrganizationUnitsSuccess(units.Count);
    }

    private async Task SeedCostCentersAsync(CancellationToken cancellationToken)
    {
        if (await dbContext.CostCenters.AnyAsync(cancellationToken).ConfigureAwait(false))
        {
            return;
        }

        var legalEntities = await dbContext.LegalEntities
            .Include(l => l.Branches)
            .ToDictionaryAsync(l => l.Code, StringComparer.OrdinalIgnoreCase, cancellationToken)
            .ConfigureAwait(false);

        var orgUnits = await dbContext.OrganizationUnits
            .ToDictionaryAsync(u => u.Code, StringComparer.OrdinalIgnoreCase, cancellationToken)
            .ConfigureAwait(false);

        var vs = legalEntities["VILLSOURCE"];
        var pd = legalEntities["PANDORA"];
        var zap = legalEntities["ZAP"];
        var bm = legalEntities["BUZMAG"];

        var vsHqBranchId = vs.Branches.First(b => b.IsHeadOffice).Id;
        var pdHqBranchId = pd.Branches.First(b => b.IsHeadOffice).Id;
        var zapHqBranchId = zap.Branches.First(b => b.IsHeadOffice).Id;
        var zapSiamBranchId = zap.Branches.FirstOrDefault(b => b.BranchCode == "00001")?.Id ?? zapHqBranchId;
        var bmHqBranchId = bm.Branches.First(b => b.IsHeadOffice).Id;

        // Villsource Cost Centers
        var ccVsHq = CostCenter.Create(
            vs.Id, "CC-VS-HQ", "ศูนย์ต้นทุนโฮลดิ้ง", "Villsource Holding Cost Center",
            CostCenterFunctionType.Administrative, "Group holding corporate administration.",
            defaultTaxBranchId: vsHqBranchId, orgUnitId: orgUnits["VS-HQ"].Id);

        var ccVsFin = CostCenter.Create(
            vs.Id, "CC-VS-FIN", "ศูนย์ต้นทุนการเงินกลุ่ม", "Group Finance Cost Center",
            CostCenterFunctionType.SharedServices, "Shared group finance and accounting pool.",
            parentCostCenterId: ccVsHq.Id, defaultTaxBranchId: vsHqBranchId, orgUnitId: orgUnits["VS-FIN"].Id);

        var ccVsHr = CostCenter.Create(
            vs.Id, "CC-VS-HR", "ศูนย์ต้นทุนทรัพยากรบุคคลกลุ่ม", "Group HR Cost Center",
            CostCenterFunctionType.SharedServices, "Shared group people and culture pool.",
            parentCostCenterId: ccVsHq.Id, defaultTaxBranchId: vsHqBranchId, orgUnitId: orgUnits["VS-HR"].Id);

        // Pandora Cost Centers
        var ccPdHq = CostCenter.Create(
            pd.Id, "CC-PD-HQ", "ศูนย์ต้นทุนแพนดอร่า", "Pandora HQ Cost Center",
            CostCenterFunctionType.Administrative, "Pandora software house administration.",
            defaultTaxBranchId: pdHqBranchId, orgUnitId: orgUnits["PD-HQ"].Id);

        var ccPdEng = CostCenter.Create(
            pd.Id, "CC-PD-ENG", "ศูนย์ต้นทุนพัฒนาซอฟต์แวร์แพนดอร่า", "Pandora Engineering Cost Center",
            CostCenterFunctionType.CostOfSales, "Software house project delivery and engineering.",
            parentCostCenterId: ccPdHq.Id, defaultTaxBranchId: pdHqBranchId, orgUnitId: orgUnits["PD-ENG"].Id);

        var ccPdDes = CostCenter.Create(
            pd.Id, "CC-PD-DES", "ศูนย์ต้นทุนออกแบบแพนดอร่า", "Pandora Design Cost Center",
            CostCenterFunctionType.CostOfSales, "Product and UX/UI design delivery.",
            parentCostCenterId: ccPdHq.Id, defaultTaxBranchId: pdHqBranchId, orgUnitId: orgUnits["PD-DES"].Id);

        // Zap Cost Centers
        var ccZapHq = CostCenter.Create(
            zap.Id, "CC-ZAP-HQ", "ศูนย์ต้นทุนแซ่บ สำนักงานใหญ่", "Zap HQ Cost Center",
            CostCenterFunctionType.Administrative, "Restaurant group management and administration.",
            defaultTaxBranchId: zapHqBranchId, orgUnitId: orgUnits["ZAP-HQ"].Id);

        var ccZapSiam = CostCenter.Create(
            zap.Id, "CC-ZAP-SIAM", "ศูนย์ต้นทุนสาขาสยาม", "Zap Siam Branch Cost Center",
            CostCenterFunctionType.CostOfSales, "Siam flagship restaurant branch operations.",
            parentCostCenterId: ccZapHq.Id, defaultTaxBranchId: zapSiamBranchId, orgUnitId: orgUnits["ZAP-SIAM"].Id);

        var ccZapKit = CostCenter.Create(
            zap.Id, "CC-ZAP-KIT", "ศูนย์ต้นทุนครัวกลาง", "Zap Central Kitchen Cost Center",
            CostCenterFunctionType.CostOfSales, "Central kitchen food production and R&D.",
            parentCostCenterId: ccZapHq.Id, defaultTaxBranchId: zapHqBranchId, orgUnitId: orgUnits["ZAP-KITCHEN"].Id);

        // BuzMag Cost Centers
        var ccBmHq = CostCenter.Create(
            bm.Id, "CC-BM-HQ", "ศูนย์ต้นทุนบัซแม็ก", "BuzMag HQ Cost Center",
            CostCenterFunctionType.Administrative, "BuzMag ERP tech administration.",
            defaultTaxBranchId: bmHqBranchId, orgUnitId: orgUnits["BM-HQ"].Id);

        var ccBmRd = CostCenter.Create(
            bm.Id, "CC-BM-RD", "ศูนย์ต้นทุนวิจัยและพัฒนา ERP", "BuzMag ERP R&D Cost Center",
            CostCenterFunctionType.ResearchAndDevelopment, "Core ERP platform research and engineering.",
            parentCostCenterId: ccBmHq.Id, defaultTaxBranchId: bmHqBranchId, orgUnitId: orgUnits["BM-RD"].Id);

        var ccBmImp = CostCenter.Create(
            bm.Id, "CC-BM-IMP", "ศูนย์ต้นทุนวางระบบ ERP", "BuzMag Implementation Cost Center",
            CostCenterFunctionType.CostOfSales, "ERP onboarding and customer implementation.",
            parentCostCenterId: ccBmHq.Id, defaultTaxBranchId: bmHqBranchId, orgUnitId: orgUnits["BM-IMP"].Id);

        var ccBmSales = CostCenter.Create(
            bm.Id, "CC-BM-SALES", "ศูนย์ต้นทุนฝ่ายขายบัซแม็ก", "BuzMag Sales Cost Center",
            CostCenterFunctionType.SellingAndDistribution, "Enterprise B2B sales and marketing.",
            parentCostCenterId: ccBmHq.Id, defaultTaxBranchId: bmHqBranchId, orgUnitId: orgUnits["BM-SALES"].Id);

        List<CostCenter> costCenters =
        [
            ccVsHq, ccVsFin, ccVsHr,
            ccPdHq, ccPdEng, ccPdDes,
            ccZapHq, ccZapSiam, ccZapKit,
            ccBmHq, ccBmRd, ccBmImp, ccBmSales
        ];

        await dbContext.CostCenters.AddRangeAsync(costCenters, cancellationToken).ConfigureAwait(false);
        await SaveSeedChangesAsync(cancellationToken).ConfigureAwait(false);
        LogSeedCostCentersSuccess(costCenters.Count);
    }

    private async Task SeedPositionsAndLeadershipAsync(CancellationToken cancellationToken)
    {
        if (await dbContext.Positions.AnyAsync(cancellationToken).ConfigureAwait(false))
        {
            return;
        }

        var legalEntities = await dbContext.LegalEntities
            .Include(l => l.Branches)
            .ToDictionaryAsync(l => l.Code, StringComparer.OrdinalIgnoreCase, cancellationToken)
            .ConfigureAwait(false);

        var orgUnits = await dbContext.OrganizationUnits
            .ToDictionaryAsync(u => u.Code, StringComparer.OrdinalIgnoreCase, cancellationToken)
            .ConfigureAwait(false);

        var jobs = await dbContext.Jobs
            .ToDictionaryAsync(j => j.Code, StringComparer.OrdinalIgnoreCase, cancellationToken)
            .ConfigureAwait(false);

        var grades = await dbContext.JobGrades
            .ToDictionaryAsync(g => g.Code, StringComparer.OrdinalIgnoreCase, cancellationToken)
            .ConfigureAwait(false);

        var costCenters = await dbContext.CostCenters
            .ToDictionaryAsync(c => c.Code, StringComparer.OrdinalIgnoreCase, cancellationToken)
            .ConfigureAwait(false);

        var vs = legalEntities["VILLSOURCE"];
        var pd = legalEntities["PANDORA"];
        var zap = legalEntities["ZAP"];
        var bm = legalEntities["BUZMAG"];

        var vsHqBranchId = vs.Branches.First(b => b.IsHeadOffice).Id;
        var pdHqBranchId = pd.Branches.First(b => b.IsHeadOffice).Id;
        var zapHqBranchId = zap.Branches.First(b => b.IsHeadOffice).Id;
        var zapSiamBranchId = zap.Branches.FirstOrDefault(b => b.BranchCode == "00001")?.Id ?? zapHqBranchId;
        var bmHqBranchId = bm.Branches.First(b => b.IsHeadOffice).Id;

        // =====================================================================
        // 1. Villsource Holding Positions
        // =====================================================================
        var posVsCeo = Position.Create(
            vs.Id, orgUnits["VS-HQ"].Id, jobs["CEO"].Id, grades["E1"].Id,
            "POS-VS-CEO", "ประธานเจ้าหน้าที่บริหารกลุ่มบริษัท", "Group Chief Executive Officer",
            description: "Top-level executive overseeing Villsource Holding and all subsidiaries.",
            costCenterId: costCenters["CC-VS-HQ"].Id, workLocationTaxBranchId: vsHqBranchId,
            approvalLimitAmount: 20_000_000m, approvalLimitCurrency: "THB",
            isPrimaryLeadership: true);

        var posVsCfo = Position.Create(
            vs.Id, orgUnits["VS-FIN"].Id, jobs["CFO"].Id, grades["E1"].Id,
            "POS-VS-CFO", "ประธานเจ้าหน้าที่ฝ่ายการเงินกลุ่มบริษัท", "Group Chief Financial Officer",
            costCenterId: costCenters["CC-VS-FIN"].Id, workLocationTaxBranchId: vsHqBranchId,
            approvalLimitAmount: 10_000_000m, approvalLimitCurrency: "THB",
            reportsToPositionId: posVsCeo.Id, isPrimaryLeadership: true);

        var posVsFinSpec = Position.Create(
            vs.Id, orgUnits["VS-FIN"].Id, jobs["FIN-SPEC"].Id, grades["L2"].Id,
            "POS-VS-FIN-SPEC", "เจ้าหน้าที่การเงินกลุ่มอาวุโส", "Group Finance Specialist",
            costCenterId: costCenters["CC-VS-FIN"].Id, workLocationTaxBranchId: vsHqBranchId,
            approvalLimitAmount: 50_000m, approvalLimitCurrency: "THB",
            reportsToPositionId: posVsCfo.Id);

        var posVsHrDir = Position.Create(
            vs.Id, orgUnits["VS-HR"].Id, jobs["HR-DIR"].Id, grades["D1"].Id,
            "POS-VS-HR-DIR", "ผู้อำนวยการฝ่ายทรัพยากรบุคคลกลุ่ม", "Group HR Director",
            costCenterId: costCenters["CC-VS-HR"].Id, workLocationTaxBranchId: vsHqBranchId,
            approvalLimitAmount: 1_500_000m, approvalLimitCurrency: "THB",
            reportsToPositionId: posVsCeo.Id, isPrimaryLeadership: true);

        var posVsHrSpec = Position.Create(
            vs.Id, orgUnits["VS-HR"].Id, jobs["HR-SPEC"].Id, grades["L2"].Id,
            "POS-VS-HR-SPEC", "เจ้าหน้าที่ทรัพยากรบุคคล", "People Operations Specialist",
            costCenterId: costCenters["CC-VS-HR"].Id, workLocationTaxBranchId: vsHqBranchId,
            reportsToPositionId: posVsHrDir.Id);

        // =====================================================================
        // 2. Pandora Software House Positions
        // =====================================================================
        var posPdMd = Position.Create(
            pd.Id, orgUnits["PD-HQ"].Id, jobs["MD"].Id, grades["D1"].Id,
            "POS-PD-MD", "กรรมการผู้จัดการ แพนดอร่า", "Managing Director (Pandora)",
            description: "Leads Pandora Software House; dotted-line reporting to Group CEO.",
            costCenterId: costCenters["CC-PD-HQ"].Id, workLocationTaxBranchId: pdHqBranchId,
            approvalLimitAmount: 3_000_000m, approvalLimitCurrency: "THB",
            dottedLinePositionId: posVsCeo.Id, isPrimaryLeadership: true);

        var posPdEngMgr = Position.Create(
            pd.Id, orgUnits["PD-ENG"].Id, jobs["ENG-MGR"].Id, grades["M1"].Id,
            "POS-PD-ENG-MGR", "ผู้จัดการฝ่ายวิศวกรรมซอฟต์แวร์", "Engineering Manager",
            costCenterId: costCenters["CC-PD-ENG"].Id, workLocationTaxBranchId: pdHqBranchId,
            approvalLimitAmount: 500_000m, approvalLimitCurrency: "THB",
            reportsToPositionId: posPdMd.Id, isPrimaryLeadership: true);

        var posPdBeLead = Position.Create(
            pd.Id, orgUnits["PD-BE"].Id, jobs["TECH-LEAD"].Id, grades["L4"].Id,
            "POS-PD-BE-LEAD", "หัวหน้าทีม Backend & Cloud", "Backend Tech Lead",
            costCenterId: costCenters["CC-PD-ENG"].Id, workLocationTaxBranchId: pdHqBranchId,
            approvalLimitAmount: 100_000m, approvalLimitCurrency: "THB",
            reportsToPositionId: posPdEngMgr.Id, isPrimaryLeadership: true);

        var posPdSweSr = Position.Create(
            pd.Id, orgUnits["PD-BE"].Id, jobs["SWE-SR"].Id, grades["L3"].Id,
            "POS-PD-SWE-SR", "วิศวกรซอฟต์แวร์อาวุโส", "Senior Backend Engineer",
            costCenterId: costCenters["CC-PD-ENG"].Id, workLocationTaxBranchId: pdHqBranchId,
            reportsToPositionId: posPdBeLead.Id);

        var posPdSweFe = Position.Create(
            pd.Id, orgUnits["PD-FE"].Id, jobs["SWE-JR"].Id, grades["L2"].Id,
            "POS-PD-SWE-FE", "วิศวกร Frontend", "Frontend Software Engineer",
            costCenterId: costCenters["CC-PD-ENG"].Id, workLocationTaxBranchId: pdHqBranchId,
            reportsToPositionId: posPdEngMgr.Id, headcountCapacity: 2);

        var posPdUx = Position.Create(
            pd.Id, orgUnits["PD-DES"].Id, jobs["UX-DES"].Id, grades["L2"].Id,
            "POS-PD-UX", "นักออกแบบ UX/UI", "UX/UI Designer",
            costCenterId: costCenters["CC-PD-DES"].Id, workLocationTaxBranchId: pdHqBranchId,
            reportsToPositionId: posPdMd.Id);

        // =====================================================================
        // 3. Zap Restaurant Positions
        // =====================================================================
        var posZapMd = Position.Create(
            zap.Id, orgUnits["ZAP-HQ"].Id, jobs["MD"].Id, grades["D1"].Id,
            "POS-ZAP-MD", "กรรมการผู้จัดการ แซ่บ", "Managing Director (Zap)",
            description: "Leads Zap Restaurant Group; dotted-line reporting to Group CEO.",
            costCenterId: costCenters["CC-ZAP-HQ"].Id, workLocationTaxBranchId: zapHqBranchId,
            approvalLimitAmount: 3_000_000m, approvalLimitCurrency: "THB",
            dottedLinePositionId: posVsCeo.Id, isPrimaryLeadership: true);

        var posZapOpsDir = Position.Create(
            zap.Id, orgUnits["ZAP-OPS"].Id, jobs["OPS-DIR"].Id, grades["D1"].Id,
            "POS-ZAP-OPS-DIR", "ผู้อำนวยการฝ่ายปฏิบัติการร้านอาหาร", "Restaurant Operations Director",
            costCenterId: costCenters["CC-ZAP-HQ"].Id, workLocationTaxBranchId: zapHqBranchId,
            approvalLimitAmount: 1_000_000m, approvalLimitCurrency: "THB",
            reportsToPositionId: posZapMd.Id, isPrimaryLeadership: true);

        var posZapSiamMgr = Position.Create(
            zap.Id, orgUnits["ZAP-SIAM"].Id, jobs["REST-MGR"].Id, grades["M1"].Id,
            "POS-ZAP-SIAM-MGR", "ผู้จัดการสาขาสยาม", "Siam Branch Manager",
            costCenterId: costCenters["CC-ZAP-SIAM"].Id, workLocationTaxBranchId: zapSiamBranchId,
            approvalLimitAmount: 200_000m, approvalLimitCurrency: "THB",
            reportsToPositionId: posZapOpsDir.Id, isPrimaryLeadership: true);

        var posZapChef = Position.Create(
            zap.Id, orgUnits["ZAP-SIAM"].Id, jobs["CHEF"].Id, grades["L2"].Id,
            "POS-ZAP-CHEF", "เชฟประจำสาขาสยาม", "Siam Line Chef",
            costCenterId: costCenters["CC-ZAP-SIAM"].Id, workLocationTaxBranchId: zapSiamBranchId,
            reportsToPositionId: posZapSiamMgr.Id, headcountCapacity: 2);

        var posZapCrew = Position.Create(
            zap.Id, orgUnits["ZAP-SIAM"].Id, jobs["SERV-STAFF"].Id, grades["L1"].Id,
            "POS-ZAP-CREW", "พนักงานบริการสาขาสยาม", "Siam Service Crew",
            costCenterId: costCenters["CC-ZAP-SIAM"].Id, workLocationTaxBranchId: zapSiamBranchId,
            reportsToPositionId: posZapSiamMgr.Id, headcountCapacity: 5);

        var posZapHeadChef = Position.Create(
            zap.Id, orgUnits["ZAP-KITCHEN"].Id, jobs["HEAD-CHEF"].Id, grades["L4"].Id,
            "POS-ZAP-HEAD-CHEF", "หัวหน้าเชฟครัวกลาง", "Central Kitchen Head Chef",
            costCenterId: costCenters["CC-ZAP-KIT"].Id, workLocationTaxBranchId: zapHqBranchId,
            approvalLimitAmount: 150_000m, approvalLimitCurrency: "THB",
            reportsToPositionId: posZapOpsDir.Id, isPrimaryLeadership: true);

        // =====================================================================
        // 4. BuzMag ERP Tech Positions
        // =====================================================================
        var posBmMd = Position.Create(
            bm.Id, orgUnits["BM-HQ"].Id, jobs["MD"].Id, grades["D1"].Id,
            "POS-BM-MD", "กรรมการผู้จัดการ บัซแม็ก", "Managing Director (BuzMag)",
            description: "Leads BuzMag ERP Tech; dotted-line reporting to Group CEO.",
            costCenterId: costCenters["CC-BM-HQ"].Id, workLocationTaxBranchId: bmHqBranchId,
            approvalLimitAmount: 5_000_000m, approvalLimitCurrency: "THB",
            dottedLinePositionId: posVsCeo.Id, isPrimaryLeadership: true);

        var posBmCto = Position.Create(
            bm.Id, orgUnits["BM-RD"].Id, jobs["CTO"].Id, grades["E1"].Id,
            "POS-BM-CTO", "ประธานเจ้าหน้าที่ฝ่ายเทคโนโลยี บัซแม็ก", "Chief Technology Officer (BuzMag)",
            costCenterId: costCenters["CC-BM-RD"].Id, workLocationTaxBranchId: bmHqBranchId,
            approvalLimitAmount: 3_000_000m, approvalLimitCurrency: "THB",
            reportsToPositionId: posBmMd.Id, isPrimaryLeadership: true);

        var posBmCoreLead = Position.Create(
            bm.Id, orgUnits["BM-CORE"].Id, jobs["TECH-LEAD"].Id, grades["L4"].Id,
            "POS-BM-CORE-LEAD", "หัวหน้าทีม Core ERP", "Core ERP Tech Lead",
            costCenterId: costCenters["CC-BM-RD"].Id, workLocationTaxBranchId: bmHqBranchId,
            approvalLimitAmount: 150_000m, approvalLimitCurrency: "THB",
            reportsToPositionId: posBmCto.Id, isPrimaryLeadership: true);

        var posBmSweSr = Position.Create(
            bm.Id, orgUnits["BM-CORE"].Id, jobs["SWE-SR"].Id, grades["L3"].Id,
            "POS-BM-SWE-SR", "วิศวกรซอฟต์แวร์ ERP อาวุโส", "Senior ERP Software Engineer",
            costCenterId: costCenters["CC-BM-RD"].Id, workLocationTaxBranchId: bmHqBranchId,
            reportsToPositionId: posBmCoreLead.Id, headcountCapacity: 2);

        var posBmQa = Position.Create(
            bm.Id, orgUnits["BM-CORE"].Id, jobs["QA-ENG"].Id, grades["L2"].Id,
            "POS-BM-QA", "วิศวกรทดสอบระบบ ERP", "ERP QA Engineer",
            costCenterId: costCenters["CC-BM-RD"].Id, workLocationTaxBranchId: bmHqBranchId,
            reportsToPositionId: posBmCoreLead.Id);

        var posBmImpMgr = Position.Create(
            bm.Id, orgUnits["BM-IMP"].Id, jobs["ERP-MGR"].Id, grades["M2"].Id,
            "POS-BM-IMP-MGR", "ผู้จัดการฝ่ายวางระบบ ERP", "ERP Implementation Manager",
            costCenterId: costCenters["CC-BM-IMP"].Id, workLocationTaxBranchId: bmHqBranchId,
            approvalLimitAmount: 500_000m, approvalLimitCurrency: "THB",
            reportsToPositionId: posBmMd.Id, isPrimaryLeadership: true);

        var posBmErpCons = Position.Create(
            bm.Id, orgUnits["BM-IMP"].Id, jobs["ERP-CONS"].Id, grades["L3"].Id,
            "POS-BM-ERP-CONS", "ที่ปรึกษาระบบ ERP", "ERP Functional Consultant",
            costCenterId: costCenters["CC-BM-IMP"].Id, workLocationTaxBranchId: bmHqBranchId,
            reportsToPositionId: posBmImpMgr.Id, headcountCapacity: 2);

        var posBmSalesMgr = Position.Create(
            bm.Id, orgUnits["BM-SALES"].Id, jobs["SALES-MGR"].Id, grades["M1"].Id,
            "POS-BM-SALES-MGR", "ผู้จัดการฝ่ายขายองค์กร", "Enterprise Sales Manager",
            costCenterId: costCenters["CC-BM-SALES"].Id, workLocationTaxBranchId: bmHqBranchId,
            approvalLimitAmount: 400_000m, approvalLimitCurrency: "THB",
            reportsToPositionId: posBmMd.Id, isPrimaryLeadership: true);

        var posBmAe = Position.Create(
            bm.Id, orgUnits["BM-SALES"].Id, jobs["AE"].Id, grades["L2"].Id,
            "POS-BM-AE", "ผู้ดูแลลูกค้ารายใหญ่", "Account Executive",
            costCenterId: costCenters["CC-BM-SALES"].Id, workLocationTaxBranchId: bmHqBranchId,
            reportsToPositionId: posBmSalesMgr.Id, headcountCapacity: 2);

        List<Position> positions =
        [
            // Villsource
            posVsCeo, posVsCfo, posVsFinSpec, posVsHrDir, posVsHrSpec,
            // Pandora
            posPdMd, posPdEngMgr, posPdBeLead, posPdSweSr, posPdSweFe, posPdUx,
            // Zap
            posZapMd, posZapOpsDir, posZapSiamMgr, posZapChef, posZapCrew, posZapHeadChef,
            // BuzMag
            posBmMd, posBmCto, posBmCoreLead, posBmSweSr, posBmQa, posBmImpMgr, posBmErpCons, posBmSalesMgr, posBmAe
        ];

        await dbContext.Positions.AddRangeAsync(positions, cancellationToken).ConfigureAwait(false);
        await SaveSeedChangesAsync(cancellationToken).ConfigureAwait(false);

        // Assign leadership positions onto Organization Units
        orgUnits["VS-HQ"].AssignManagerPosition(posVsCeo);
        orgUnits["VS-FIN"].AssignManagerPosition(posVsCfo);
        orgUnits["VS-HR"].AssignManagerPosition(posVsHrDir);

        orgUnits["PD-HQ"].AssignManagerPosition(posPdMd);
        orgUnits["PD-ENG"].AssignManagerPosition(posPdEngMgr);
        orgUnits["PD-BE"].AssignManagerPosition(posPdBeLead);

        orgUnits["ZAP-HQ"].AssignManagerPosition(posZapMd);
        orgUnits["ZAP-OPS"].AssignManagerPosition(posZapOpsDir);
        orgUnits["ZAP-SIAM"].AssignManagerPosition(posZapSiamMgr);
        orgUnits["ZAP-KITCHEN"].AssignManagerPosition(posZapHeadChef);

        orgUnits["BM-HQ"].AssignManagerPosition(posBmMd);
        orgUnits["BM-RD"].AssignManagerPosition(posBmCto);
        orgUnits["BM-CORE"].AssignManagerPosition(posBmCoreLead);
        orgUnits["BM-IMP"].AssignManagerPosition(posBmImpMgr);
        orgUnits["BM-SALES"].AssignManagerPosition(posBmSalesMgr);

        await SaveSeedChangesAsync(cancellationToken).ConfigureAwait(false);
        LogSeedPositionsSuccess(positions.Count);
    }

    private async Task SeedPositionDelegationsAsync(CancellationToken cancellationToken)
    {
        if (await dbContext.PositionDelegations.AnyAsync(cancellationToken).ConfigureAwait(false))
        {
            return;
        }

        var legalEntities = await dbContext.LegalEntities
            .ToDictionaryAsync(l => l.Code, StringComparer.OrdinalIgnoreCase, cancellationToken)
            .ConfigureAwait(false);

        var positions = await dbContext.Positions
            .ToDictionaryAsync(p => p.Code, StringComparer.OrdinalIgnoreCase, cancellationToken)
            .ConfigureAwait(false);

        var now = DateTimeOffset.UtcNow;

        var vsCeoToCfo = PositionDelegation.Create(
            legalEntities["VILLSOURCE"].Id,
            positions["POS-VS-CEO"].Id,
            positions["POS-VS-CFO"].Id,
            DelegationType.ApprovalOnly,
            now.AddDays(-2),
            now.AddDays(7),
            reason: "Group CEO Overseas Business Trip");

        var bmCtoToCoreLead = PositionDelegation.Create(
            legalEntities["BUZMAG"].Id,
            positions["POS-BM-CTO"].Id,
            positions["POS-BM-CORE-LEAD"].Id,
            DelegationType.ActingFull,
            now.AddDays(-3),
            now.AddDays(10),
            reason: "CTO Annual Leave");

        var zapOpsDirToSiamMgr = PositionDelegation.Create(
            legalEntities["ZAP"].Id,
            positions["POS-ZAP-OPS-DIR"].Id,
            positions["POS-ZAP-SIAM-MGR"].Id,
            DelegationType.SpecificDocuments,
            now.AddDays(-1),
            now.AddDays(14),
            documentTypeScope: "PR,PO",
            reason: "Branch Procurement Delegation");

        List<PositionDelegation> delegations =
        [
            vsCeoToCfo,
            bmCtoToCoreLead,
            zapOpsDirToSiamMgr
        ];

        await dbContext.PositionDelegations.AddRangeAsync(delegations, cancellationToken).ConfigureAwait(false);
        await SaveSeedChangesAsync(cancellationToken).ConfigureAwait(false);
        LogSeedPositionDelegationsSuccess(delegations.Count);
    }

    [LoggerMessage(LogLevel.Information, "[Organization] applied migrations")]
    partial void LogMigrationsApplied();

    [LoggerMessage(LogLevel.Information, "[Organization] seeding organization data for tenant {Tenant}")]
    partial void LogSeedingStarted(string tenant);

    [LoggerMessage(LogLevel.Information, "[Organization] seeded {LegalEntitiesCount} LegalEntities successfully")]
    partial void LogSeedLegalEntitiesSuccess(int legalEntitiesCount);

    [LoggerMessage(LogLevel.Information, "[Organization] seeded {JobFamiliesCount} JobFamilies successfully")]
    partial void LogSeedJobFamiliesSuccess(int jobFamiliesCount);

    [LoggerMessage(LogLevel.Information, "[Organization] seeded {JobGradesCount} JobGrades successfully")]
    partial void LogSeedJobGradesSuccess(int jobGradesCount);

    [LoggerMessage(LogLevel.Information, "[Organization] seeded {JobsCount} Jobs successfully")]
    partial void LogSeedJobsSuccess(int jobsCount);

    [LoggerMessage(LogLevel.Information, "[Organization] seeded {OrganizationTypeCount} OrganizationUnitTypes successfully")]
    partial void LogSeedOuTypesSuccess(int organizationTypeCount);

    [LoggerMessage(LogLevel.Information, "[Organization] seeded {OrganizationUnitCount} OrganizationUnits successfully")]
    partial void LogSeedOrganizationUnitsSuccess(int organizationUnitCount);

    [LoggerMessage(LogLevel.Information, "[Organization] seeded {CostCentersCount} CostCenters successfully")]
    partial void LogSeedCostCentersSuccess(int costCentersCount);

    [LoggerMessage(LogLevel.Information, "[Organization] seeded {PositionsCount} Positions successfully")]
    partial void LogSeedPositionsSuccess(int positionsCount);

    [LoggerMessage(LogLevel.Information, "[Organization] seeded {DelegationsCount} PositionDelegations successfully")]
    partial void LogSeedPositionDelegationsSuccess(int delegationsCount);
}

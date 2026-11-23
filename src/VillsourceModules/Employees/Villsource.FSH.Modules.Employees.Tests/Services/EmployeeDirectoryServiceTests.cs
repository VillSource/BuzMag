using NSubstitute;
using Villsource.FSH.Modules.Employees.Contracts.Constants;
using Villsource.FSH.Modules.Employees.Domain.Employees;
using Villsource.FSH.Modules.Employees.Domain.Employments;
using Villsource.FSH.Modules.Employees.Services;
using Villsource.FSH.Modules.Employees.Tests.Helpers;
using Villsource.FSH.Modules.Organization.Contracts.Services;
using Villsource.FSH.Modules.Organization.Contracts.Services.Dtos;

namespace Villsource.FSH.Modules.Employees.Tests.Services;

public sealed class EmployeeDirectoryServiceTests
{
    private readonly EmployeesTestContextFactory _factory = new();

    [Fact]
    public async Task Lookup_And_ChainOfCommand_Bridging_Should_Resolve_Manager_And_DirectReports()
    {
        await using var db = _factory.CreateEmployeesContext();
        var now = new DateTimeOffset(2026, 6, 1, 12, 0, 0, TimeSpan.Zero);

        var mgr = Employee.Create(
            "LE-1", "EMP-MGR", "Ms.", "Boss", "One", "Ms.", "Boss", "One",
            "boss@example.com", EmploymentType.FullTime.Key, EmployeeStatus.Active.Key,
            now.AddYears(-2), userId: "uid-boss");

        var staff = Employee.Create(
            "LE-1", "EMP-DEV", "Mr.", "Dev", "Two", "Mr.", "Dev", "Two",
            "dev@example.com", EmploymentType.FullTime.Key, EmployeeStatus.Active.Key,
            now.AddYears(-1), userId: "uid-dev");

        var actingMgr = Employee.Create(
            "LE-1", "EMP-ACT", "Mr.", "Act", "Three", "Mr.", "Act", "Three",
            "act@example.com", EmploymentType.FullTime.Key, EmployeeStatus.Active.Key,
            now.AddYears(-1), userId: "uid-act");

        var mgrAssign = Employment.Create(
            mgr.Id, mgr.ReferenceId, "POS-MGR", "MGR", "Manager", "LE-1", "OU-ENG",
            EmploymentAssignmentType.Primary.Key, true, now.AddYears(-1));

        var staffAssign = Employment.Create(
            staff.Id, staff.ReferenceId, "POS-DEV", "DEV", "Developer", "LE-1", "OU-ENG",
            EmploymentAssignmentType.Primary.Key, true, now.AddMonths(-6));

        var actingAssign = Employment.Create(
            actingMgr.Id, actingMgr.ReferenceId, "POS-MGR", "MGR", "Manager", "LE-1", "OU-ENG",
            EmploymentAssignmentType.Acting.Key, false, now.AddDays(-2), now.AddDays(5));

        await db.Employees.AddRangeAsync(mgr, staff, actingMgr);
        await db.Employments.AddRangeAsync(mgrAssign, staffAssign, actingAssign);
        await db.SaveChangesAsync();
        db.ChangeTracker.Clear();

        var mgrPosDto = SamplePosition("POS-MGR", "MGR", "Manager");
        var devPosDto = SamplePosition("POS-DEV", "DEV", "Developer");

        var coc = Substitute.For<IChainOfCommandService>();
        coc.ResolveEffectiveManagerAsync("POS-DEV", null, true, true, now, Arg.Any<CancellationToken>())
            .Returns(new EffectiveManagerResolutionDto(
                1, ManagerResolutionSource.DirectReporting, mgrPosDto, mgrPosDto, false, null));

        coc.ResolveApprovalChainAsync("POS-DEV", null, 15, true, now, Arg.Any<CancellationToken>())
            .Returns([new EffectiveManagerResolutionDto(1, ManagerResolutionSource.DirectReporting, mgrPosDto, mgrPosDto, false, null)]);

        coc.GetDirectReportsAsync("POS-MGR", false, now, Arg.Any<CancellationToken>())
            .Returns([devPosDto]);

        var sut = new EmployeeDirectoryService(db, coc);

        var byUser = await sut.GetByUserIdAsync("uid-dev");
        byUser.ShouldNotBeNull();
        byUser.PrimaryPositionRefId.ShouldBe("POS-DEV");

        var resolvedMgr = await sut.ResolveEffectiveManagerByUserIdAsync("uid-dev", asOfUtc: now);
        resolvedMgr.ShouldNotBeNull();
        resolvedMgr.EffectiveManagerEmployees.Select(e => e.UserId).ShouldContain("uid-boss");
        resolvedMgr.EffectiveManagerEmployees.Select(e => e.UserId).ShouldContain("uid-act");

        var approvalChain = await sut.ResolveApprovalChainAsync(staff.ReferenceId, asOfUtc: now);
        approvalChain.Count.ShouldBe(1);
        approvalChain[0].EffectiveApproverEmployees.Count.ShouldBe(2);

        var directReports = await sut.GetDirectReportEmployeesAsync(mgr.ReferenceId, asOfUtc: now);
        directReports.Select(d => d.RefId).ShouldBe([staff.ReferenceId]);

        // Exclude acting on GetPositionIncumbentsAsync when includeActing = false
        var nonActing = await sut.GetPositionIncumbentsAsync("POS-MGR", includeActing: false, asOfUtc: now);
        nonActing.Select(i => i.Employee.RefId).ShouldBe([mgr.ReferenceId]);
    }

    private static ChainOfCommandPositionDto SamplePosition(string refId, string code, string title) =>
        new(refId, code, title, title, "LE-1", "OU-ENG", "ENG", "Engineering",
            "JOB", "G4", 4, "MANAGEMENT", 100_000m, "THB", true, true, null, null);
}

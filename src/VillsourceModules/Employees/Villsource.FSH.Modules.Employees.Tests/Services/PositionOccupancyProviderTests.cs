using Villsource.FSH.Modules.Employees.Contracts.Constants;
using Villsource.FSH.Modules.Employees.Domain.Employees;
using Villsource.FSH.Modules.Employees.Domain.Employments;
using Villsource.FSH.Modules.Employees.Services;
using Villsource.FSH.Modules.Employees.Tests.Helpers;
using Villsource.FSH.Modules.Organization.Contracts.v1.Positions.Queries;
using Villsource.FSH.Modules.Organization.Domain.JobGrades;
using Villsource.FSH.Modules.Organization.Domain.Jobs;
using Villsource.FSH.Modules.Organization.Domain.LegalEntities;
using Villsource.FSH.Modules.Organization.Domain.OrganizationUnits;
using Villsource.FSH.Modules.Organization.Domain.OrganizationUnitTypes;
using Villsource.FSH.Modules.Organization.Domain.Positions;
using Villsource.FSH.Modules.Organization.Features.v1.Positions.Queries;

namespace Villsource.FSH.Modules.Employees.Tests.Services;

public sealed class PositionOccupancyProviderTests
{
    private readonly EmployeesTestContextFactory _factory = new();

    [Fact]
    public async Task Organization_GetVacancyStatus_Should_Compute_Real_FilledCount_From_OccupancyProvider()
    {
        await using var orgDb = _factory.CreateOrganizationContext();
        await using var empDb = _factory.CreateEmployeesContext();
        var now = new DateTimeOffset(2026, 6, 1, 12, 0, 0, TimeSpan.Zero);

        var le = LegalEntity.Create("TH", "TH", "TH Corp", "TH Corp", "0105560012345", "THB");
        var ouType = OrganizationUnitType.Create("DEPT", "Dept", "Dept", 1);
        var ou = OrganizationUnit.Create("OU-ENG", "Eng", "Eng", ouType.Id, null, le.Id);
        var grade = JobGrade.Create("G2", "G2", "G2", 2);
        var job = Job.Create("SWE", "SWE", "SWE", grade.Id);
        var pos = Position.Create(le.Id, ou.Id, job.Id, grade.Id, "POS-SWE", "Software Engineer", "Software Engineer", headcountCapacity: 3);

        orgDb.LegalEntities.Add(le);
        orgDb.OrganizationUnitTypes.Add(ouType);
        orgDb.OrganizationUnits.Add(ou);
        orgDb.JobGrades.Add(grade);
        orgDb.Jobs.Add(job);
        orgDb.Positions.Add(pos);
        await orgDb.SaveChangesAsync();

        var emp1 = Employee.Create(le.ReferenceId, "E1", "Mr.", "One", "A", "Mr.", "One", "A", "e1@example.com", EmploymentType.FullTime.Key, EmployeeStatus.Active.Key, now.AddMonths(-6));
        var emp2 = Employee.Create(le.ReferenceId, "E2", "Ms.", "Two", "B", "Ms.", "Two", "B", "e2@example.com", EmploymentType.FullTime.Key, EmployeeStatus.Active.Key, now.AddMonths(-6));
        var emp3 = Employee.Create(le.ReferenceId, "E3", "Mr.", "Three", "C", "Mr.", "Three", "C", "e3@example.com", EmploymentType.FullTime.Key, EmployeeStatus.Active.Key, now.AddMonths(-6));

        var a1 = Employment.Create(emp1.Id, emp1.ReferenceId, pos.ReferenceId, pos.Code, pos.Title, le.ReferenceId, ou.ReferenceId, EmploymentAssignmentType.Primary.Key, true, now.AddDays(-10));
        var a2 = Employment.Create(emp2.Id, emp2.ReferenceId, pos.ReferenceId, pos.Code, pos.Title, le.ReferenceId, ou.ReferenceId, EmploymentAssignmentType.Secondary.Key, false, now.AddDays(-5));
        // Acting employment must NOT reduce remaining vacancy
        var a3 = Employment.Create(emp3.Id, emp3.ReferenceId, pos.ReferenceId, pos.Code, pos.Title, le.ReferenceId, ou.ReferenceId, EmploymentAssignmentType.Acting.Key, false, now.AddDays(-1));

        await empDb.Employees.AddRangeAsync(emp1, emp2, emp3);
        await empDb.Employments.AddRangeAsync(a1, a2, a3);
        await empDb.SaveChangesAsync();

        var occupancyProvider = new PositionOccupancyProvider(empDb);
        var handler = new GetVacancyStatusQueryHandler(orgDb, occupancyProvider);

        var result = await handler.Handle(new GetVacancyStatusQuery(le.ReferenceId), CancellationToken.None);

        result.Count.ShouldBe(1);
        result[0].HeadcountCapacity.ShouldBe(3);
        result[0].FilledCount.ShouldBe(2);
        result[0].VacancyCount.ShouldBe(1);
        result[0].IsVacant.ShouldBeTrue();
    }
}

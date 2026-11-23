using FSH.Framework.Core.Context;
using Microsoft.EntityFrameworkCore;
using NSubstitute;
using Villsource.FSH.Exceptions;
using Villsource.FSH.Modules.Employees.Contracts.Constants;
using Villsource.FSH.Modules.Employees.Contracts.v1.Contracts.Commands;
using Villsource.FSH.Modules.Employees.Contracts.v1.Contracts.Queries;
using Villsource.FSH.Modules.Employees.Domain.Employees;
using Villsource.FSH.Modules.Employees.Domain.Employments;
using Villsource.FSH.Modules.Employees.Features.v1.Contracts.Commands;
using Villsource.FSH.Modules.Employees.Features.v1.Contracts.Queries;
using Villsource.FSH.Modules.Employees.Tests.Helpers;

namespace Villsource.FSH.Modules.Employees.Tests.Features;

public sealed class ContractCommandHandlerTests
{
    private readonly EmployeesTestContextFactory _factory = new();

    [Fact]
    public async Task Create_Activate_Renew_Terminate_And_Delete_Contract_Lifecycle_Should_Work()
    {
        await using var db = _factory.CreateEmployeesContext();
        var now = new DateTimeOffset(2026, 6, 1, 0, 0, 0, TimeSpan.Zero);

        var emp = Employee.Create(
            "LE-001", "EMP-C1", "Ms.", "Jane", "Doe", "Ms.", "Jane", "Doe",
            "jane@example.com", EmploymentType.FullTime.Key, EmployeeStatus.Active.Key, now.AddMonths(-1));
        var employment = Employment.Create(
            emp.Id, emp.ReferenceId, "POS-1", "DEV", "Developer", "LE-001", "OU-1",
            EmploymentAssignmentType.Primary.Key, true, now.AddMonths(-1));

        await db.Employees.AddAsync(emp);
        await db.Employments.AddAsync(employment);
        await db.SaveChangesAsync();

        var createHandler = new CreateContractCommandHandler(db);
        var draftRef = await createHandler.Handle(
            new CreateContractCommand(
                EmployeeRefId: emp.ReferenceId,
                ContractNumber: "CTR-2026-01",
                ContractType: ContractType.Probation.Key,
                StartDate: now,
                EmploymentRefId: employment.ReferenceId,
                EndDate: now.AddDays(119),
                ProbationDays: 119,
                NoticePeriodDays: 30,
                BaseSalary: 60000m,
                Currency: "THB",
                PayFrequency: PayFrequency.Monthly.Key,
                WorkSchedule: "Mon-Fri",
                WorkLocation: "Bangkok HQ",
                ActivateImmediately: false),
            CancellationToken.None);

        // Duplicate contract number in same LegalEntity must throw ConflictException
        await Should.ThrowAsync<ConflictException>(async () =>
            await createHandler.Handle(
                new CreateContractCommand(
                    emp.ReferenceId,
                    "CTR-2026-01",
                    ContractType.Permanent.Key,
                    now),
                CancellationToken.None));

        var activateHandler = new ActivateContractCommandHandler(db);
        await activateHandler.Handle(new ActivateContractCommand(draftRef, now.AddDays(-1)), CancellationToken.None);

        var renewHandler = new RenewContractCommandHandler(db);
        var renewedRef = await renewHandler.Handle(
            new RenewContractCommand(
                RefId: draftRef,
                NewContractNumber: "CTR-2026-02",
                ContractType: ContractType.Permanent.Key,
                StartDate: now.AddDays(120),
                BaseSalary: 70000m,
                Currency: "THB",
                PayFrequency: PayFrequency.Monthly.Key),
            CancellationToken.None);

        db.ChangeTracker.Clear();

        var oldEntity = await db.Contracts.FirstAsync(c => c.ReferenceId == draftRef);
        var newEntity = await db.Contracts.FirstAsync(c => c.ReferenceId == renewedRef);
        oldEntity.Status.ShouldBe(ContractStatus.Renewed.Key);
        oldEntity.IsActive.ShouldBeFalse();
        newEntity.Status.ShouldBe(ContractStatus.Active.Key);
        newEntity.IsActive.ShouldBeTrue();
        newEntity.EmploymentId.ShouldBe(employment.Id);

        // Verify GetEmploymentContracts returns both and ActiveOnly returns the new contract
        var empContractsHandler = new GetEmploymentContractsQueryHandler(db);
        var activeOnly = await empContractsHandler.Handle(
            new GetEmploymentContractsQuery(employment.ReferenceId, ActiveOnly: true),
            CancellationToken.None);
        activeOnly.Count.ShouldBe(1);
        activeOnly[0].RefId.ShouldBe(renewedRef);

        // Delete active must fail until terminated
        var currentUser = Substitute.For<ICurrentUser>();
        currentUser.GetUserId().Returns(Guid.CreateVersion7());
        var deleteHandler = new DeleteContractCommandHandler(db, currentUser);

        await Should.ThrowAsync<ConflictException>(async () =>
            await deleteHandler.Handle(new DeleteContractCommand(renewedRef), CancellationToken.None));

        var terminateHandler = new TerminateContractCommandHandler(db);
        await terminateHandler.Handle(
            new TerminateContractCommand(renewedRef, now.AddYears(1), "Resigned"),
            CancellationToken.None);

        await deleteHandler.Handle(new DeleteContractCommand(renewedRef), CancellationToken.None);
        var deletedCheck = await db.Contracts.IgnoreQueryFilters().FirstAsync(c => c.ReferenceId == renewedRef);
        deletedCheck.IsDeleted.ShouldBeTrue();
    }

    [Fact]
    public async Task CreateContract_With_Employment_Belonging_To_Different_Employee_Should_Throw_Conflict()
    {
        await using var db = _factory.CreateEmployeesContext();
        var now = new DateTimeOffset(2026, 6, 1, 0, 0, 0, TimeSpan.Zero);

        var emp1 = Employee.Create("LE-001", "E-1", "Mr.", "A", "B", "Mr.", "A", "B", "a@x.com", EmploymentType.FullTime.Key, EmployeeStatus.Active.Key, now);
        var emp2 = Employee.Create("LE-001", "E-2", "Ms.", "C", "D", "Ms.", "C", "D", "c@x.com", EmploymentType.FullTime.Key, EmployeeStatus.Active.Key, now);
        var employmentOfEmp2 = Employment.Create(emp2.Id, emp2.ReferenceId, "POS-1", "P1", "Pos 1", "LE-001", "OU-1", EmploymentAssignmentType.Primary.Key, true, now);

        await db.Employees.AddRangeAsync(emp1, emp2);
        await db.Employments.AddAsync(employmentOfEmp2);
        await db.SaveChangesAsync();

        var handler = new CreateContractCommandHandler(db);
        await Should.ThrowAsync<ConflictException>(async () =>
            await handler.Handle(
                new CreateContractCommand(
                    emp1.ReferenceId,
                    "CTR-MISMATCH-01",
                    ContractType.Permanent.Key,
                    now,
                    EmploymentRefId: employmentOfEmp2.ReferenceId),
                CancellationToken.None));
    }
}

using Mediator;
using Microsoft.EntityFrameworkCore;
using NSubstitute;
using Villsource.FSH.Exceptions;
using Villsource.FSH.Modules.Employees.Contracts.Constants;
using Villsource.FSH.Modules.Employees.Contracts.v1.Employments.Commands;
using Villsource.FSH.Modules.Employees.Contracts.v1.Employments.Queries;
using Villsource.FSH.Modules.Employees.Domain.Contracts;
using Villsource.FSH.Modules.Employees.Domain.Employees;
using Villsource.FSH.Modules.Employees.Features.v1.Employments.Commands;
using Villsource.FSH.Modules.Employees.Features.v1.Employments.Queries;
using Villsource.FSH.Modules.Employees.Tests.Helpers;
using Villsource.FSH.Modules.Organization.Contracts.v1.Positions.Dtos;
using Villsource.FSH.Modules.Organization.Contracts.v1.Positions.Queries;

namespace Villsource.FSH.Modules.Employees.Tests.Features;

public sealed class EmploymentCommandHandlerTests
{
    private readonly EmployeesTestContextFactory _factory = new();

    [Fact]
    public async Task AssignEmployment_Should_Enforce_HeadcountCapacity_And_Exclude_Acting()
    {
        await using var db = _factory.CreateEmployeesContext();
        var now = new DateTimeOffset(2026, 6, 1, 0, 0, 0, TimeSpan.Zero);

        var e1 = CreateEmp("E-1");
        var e2 = CreateEmp("E-2");
        var e3 = CreateEmp("E-3");
        await db.Employees.AddRangeAsync(e1, e2, e3);
        await db.SaveChangesAsync();

        var sender = MockPositionSender("POS-CAP1", "LE-001", "OU-ENG", headcountCapacity: 1);
        var handler = new AssignEmploymentCommandHandler(db, sender);

        var firstRef = await handler.Handle(
            new AssignEmploymentCommand(
                e1.ReferenceId,
                "POS-CAP1",
                EmploymentAssignmentType.Primary.Key,
                true,
                now),
            CancellationToken.None);

        firstRef.ShouldNotBeNullOrWhiteSpace();

        // Second headcount-consuming assignment should fail because capacity is 1
        await Should.ThrowAsync<ConflictException>(async () =>
            await handler.Handle(
                new AssignEmploymentCommand(
                    e2.ReferenceId,
                    "POS-CAP1",
                    EmploymentAssignmentType.Primary.Key,
                    true,
                    now),
                CancellationToken.None));

        // Acting coverage does NOT consume headcount capacity and should succeed
        var actingRef = await handler.Handle(
            new AssignEmploymentCommand(
                e3.ReferenceId,
                "POS-CAP1",
                EmploymentAssignmentType.Acting.Key,
                false,
                now),
            CancellationToken.None);

        actingRef.ShouldNotBeNullOrWhiteSpace();
    }

    [Fact]
    public async Task AssignEmployment_Should_EndExistingPrimary_When_Flag_Set_And_Reject_CrossEntity_Primary()
    {
        await using var db = _factory.CreateEmployeesContext();
        var now = new DateTimeOffset(2026, 6, 1, 0, 0, 0, TimeSpan.Zero);

        var emp = CreateEmp("E-PROMO", legalEntityRefId: "LE-001");
        await db.Employees.AddAsync(emp);
        await db.SaveChangesAsync();

        var sender = Substitute.For<ISender>();
        SetupPosition(sender, "POS-A", "LE-001", "OU-1", headcountCapacity: 2);
        SetupPosition(sender, "POS-B", "LE-001", "OU-2", headcountCapacity: 2);
        SetupPosition(sender, "POS-OTHER-LE", "LE-OTHER", "OU-9", headcountCapacity: 2);

        var handler = new AssignEmploymentCommandHandler(db, sender);

        var firstRef = await handler.Handle(
            new AssignEmploymentCommand(emp.ReferenceId, "POS-A", EmploymentAssignmentType.Primary.Key, true, now.AddMonths(-3)),
            CancellationToken.None);

        // Cross-entity primary must fail
        await Should.ThrowAsync<ConflictException>(async () =>
            await handler.Handle(
                new AssignEmploymentCommand(emp.ReferenceId, "POS-OTHER-LE", EmploymentAssignmentType.Primary.Key, true, now),
                CancellationToken.None));

        // Duplicate active primary without EndExistingPrimary fails
        await Should.ThrowAsync<ConflictException>(async () =>
            await handler.Handle(
                new AssignEmploymentCommand(emp.ReferenceId, "POS-B", EmploymentAssignmentType.Primary.Key, true, now, EndExistingPrimary: false),
                CancellationToken.None));

        // With EndExistingPrimary = true, previous primary is ended cleanly
        var secondRef = await handler.Handle(
            new AssignEmploymentCommand(emp.ReferenceId, "POS-B", EmploymentAssignmentType.Primary.Key, true, now, EndExistingPrimary: true),
            CancellationToken.None);

        var firstEntity = await db.Employments.FirstAsync(a => a.ReferenceId == firstRef);
        var secondEntity = await db.Employments.FirstAsync(a => a.ReferenceId == secondRef);
        firstEntity.IsActive.ShouldBeFalse();
        secondEntity.IsActive.ShouldBeTrue();
        secondEntity.IsPrimary.ShouldBeTrue();
    }

    [Fact]
    public async Task MapEmploymentContract_Should_Link_And_Return_Contract_Details_On_GetEmployment()
    {
        await using var db = _factory.CreateEmployeesContext();
        var now = new DateTimeOffset(2026, 6, 1, 0, 0, 0, TimeSpan.Zero);

        var emp = CreateEmp("E-MAP");
        var otherEmp = CreateEmp("E-OTHER");
        var contract = EmploymentContract.Create(
            emp.Id,
            emp.ReferenceId,
            emp.LegalEntityRefId,
            "CTR-MAP-001",
            ContractType.Permanent.Key,
            now,
            baseSalary: 95000m,
            currency: "THB",
            activateImmediately: true);

        await db.Employees.AddRangeAsync(emp, otherEmp);
        await db.Contracts.AddAsync(contract);
        await db.SaveChangesAsync();

        var sender = MockPositionSender("POS-M1", "LE-001", "OU-ENG", headcountCapacity: 2);
        var assignHandler = new AssignEmploymentCommandHandler(db, sender);
        var empRef = await assignHandler.Handle(
            new AssignEmploymentCommand(emp.ReferenceId, "POS-M1", EmploymentAssignmentType.Primary.Key, true, now),
            CancellationToken.None);

        var mapHandler = new MapEmploymentContractCommandHandler(db);
        await mapHandler.Handle(new MapEmploymentContractCommand(empRef, contract.ReferenceId), CancellationToken.None);

        db.ChangeTracker.Clear();

        var detailHandler = new GetEmploymentByRefIdQueryHandler(db);
        var detail = await detailHandler.Handle(new GetEmploymentByRefIdQuery(empRef), CancellationToken.None);
        detail.ActiveContract.ShouldNotBeNull();
        detail.ActiveContract.RefId.ShouldBe(contract.ReferenceId);
        detail.ActiveContract.ContractNumber.ShouldBe("CTR-MAP-001");
        detail.Contracts.Count.ShouldBe(1);

        // Unmap by passing null ContractRefId
        await mapHandler.Handle(new MapEmploymentContractCommand(empRef, null), CancellationToken.None);
        db.ChangeTracker.Clear();

        var afterUnmap = await detailHandler.Handle(new GetEmploymentByRefIdQuery(empRef), CancellationToken.None);
        afterUnmap.ActiveContract.ShouldBeNull();
        afterUnmap.Contracts.Count.ShouldBe(0);
    }

    private static Employee CreateEmp(string code, string legalEntityRefId = "LE-001") =>
        Employee.Create(
            legalEntityRefId,
            code,
            "Mr.",
            code,
            "Test",
            "Mr.",
            code,
            "Test",
            $"{code.ToLowerInvariant()}@example.com",
            EmploymentType.FullTime.Key,
            EmployeeStatus.Active.Key,
            new DateTimeOffset(2026, 1, 1, 0, 0, 0, TimeSpan.Zero));

    private static ISender MockPositionSender(string posRefId, string leRefId, string ouRefId, int headcountCapacity)
    {
        var sender = Substitute.For<ISender>();
        SetupPosition(sender, posRefId, leRefId, ouRefId, headcountCapacity);
        return sender;
    }

    private static void SetupPosition(ISender sender, string posRefId, string leRefId, string ouRefId, int headcountCapacity)
    {
        sender.Send(Arg.Is<GetPositionByRefIdQuery>(q => q.RefId == posRefId), Arg.Any<CancellationToken>())
            .Returns(new PositionDetailDto(
                RefId: posRefId,
                LegalEntityRefId: leRefId,
                LegalEntityCode: "LE",
                LegalEntityName: "Legal Entity",
                OrgUnitRefId: ouRefId,
                Job: new PositionJobDto("JOB-1", "ENG", "Engineer"),
                JobGrade: new PositionJobGradeDto("JG-1", "G3", "Grade 3", 3),
                CostCenter: null,
                ReportsToPosition: null,
                DottedLinePosition: null,
                Code: posRefId,
                Title: $"Title {posRefId}",
                InternationalTitle: $"Title {posRefId}",
                Description: null,
                WorkLocationTaxBranchRefId: null,
                ApprovalLimitAmount: null,
                ApprovalLimitCurrency: null,
                HeadcountCapacity: headcountCapacity,
                IsPrimaryLeadership: false,
                ValidFrom: null,
                ValidTo: null,
                IsActive: true,
                DirectReports: [],
                CreatedOnUtc: DateTimeOffset.UtcNow,
                LastModifiedOnUtc: null));
    }
}

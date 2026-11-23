using Villsource.FSH.Modules.Employees.Contracts.Constants;
using Villsource.FSH.Modules.Employees.Domain.Employees;
using Villsource.FSH.Modules.Employees.Domain.Employees.Events;
using Villsource.ObjectValue;

namespace Villsource.FSH.Modules.Employees.Tests.Domain;

public sealed class EmployeeDomainTests
{
    [Fact]
    public void Create_Should_Normalize_Fields_And_Emit_DomainEvent()
    {
        var hireDate = new DateTimeOffset(2026, 1, 15, 0, 0, 0, TimeSpan.FromHours(7));
        var dob = new DateOnly(1995, 5, 20);

        var employee = Employee.Create(
            legalEntityRefId: "LE-001",
            employeeCode: " emp-001 ",
            title: "นาย",
            firstName: "สมชาย",
            lastName: "ใจดี",
            internationalTitle: "Mr.",
            internationalFirstName: "Somchai",
            internationalLastName: "Jaidee",
            workEmail: " Somchai.J@Example.COM ",
            employmentType: "full_time",
            status: "probation",
            hireDate: hireDate,
            nickname: "Chai",
            userId: "user-123",
            address: new Address("99/1", "ลาดกระบัง", "ลาดกระบัง", "กรุงเทพมหานคร", "10520"),
            dateOfBirth: dob,
            gender: "male",
            nationalId: "1100100100101",
            emergencyContactName: "Suda Jaidee",
            emergencyContactRelationship: "Spouse",
            emergencyContactPhone: "0812345678",
            probationEndDate: hireDate.AddDays(119));

        employee.EmployeeCode.ShouldBe("EMP-001");
        employee.WorkEmail.ShouldBe("somchai.j@example.com");
        employee.EmploymentType.ShouldBe(EmploymentType.FullTime.Key);
        employee.Status.ShouldBe(EmployeeStatus.Probation.Key);
        employee.Gender.ShouldBe(Gender.Male.Key);
        employee.UserId.ShouldBe("user-123");
        employee.DateOfBirth.ShouldBe(dob);
        employee.Address.Province.ShouldBe("กรุงเทพมหานคร");
        employee.DomainEvents.OfType<EmployeeCreatedDomainEvent>().Count().ShouldBe(1);
    }

    [Fact]
    public void Create_Should_Reject_Terminated_Status()
    {
        Should.Throw<InvalidOperationException>(() =>
            Employee.Create(
                legalEntityRefId: "LE-001",
                employeeCode: "EMP-002",
                title: "นาง",
                firstName: "สมหญิง",
                lastName: "ดีมาก",
                internationalTitle: "Ms.",
                internationalFirstName: "Somying",
                internationalLastName: "Deemak",
                workEmail: "somying@example.com",
                employmentType: EmploymentType.FullTime.Key,
                status: EmployeeStatus.Terminated.Key,
                hireDate: DateTimeOffset.UtcNow));
    }

    [Fact]
    public void BindUser_And_UnbindUser_Should_Emit_Events_And_Respect_Idempotency()
    {
        var employee = CreateSampleEmployee();
        employee.ClearDomainEvents();

        employee.BindUser("user-001").ShouldBeTrue();
        employee.BindUser("user-001").ShouldBeFalse();
        employee.UserId.ShouldBe("user-001");
        employee.DomainEvents.OfType<EmployeeUserBoundDomainEvent>().Count().ShouldBe(1);

        employee.UnbindUser().ShouldBeTrue();
        employee.UnbindUser().ShouldBeFalse();
        employee.UserId.ShouldBeNull();
        employee.DomainEvents.OfType<EmployeeUserUnboundDomainEvent>().Count().ShouldBe(1);
    }

    [Fact]
    public void Terminate_Should_Set_Terminated_Status_Deactivate_And_Reject_Future_BindUser()
    {
        var hireDate = new DateTimeOffset(2026, 1, 1, 0, 0, 0, TimeSpan.Zero);
        var employee = CreateSampleEmployee(hireDate: hireDate);
        employee.ClearDomainEvents();

        employee.Terminate(hireDate.AddMonths(6), "Resigned");

        employee.Status.ShouldBe(EmployeeStatus.Terminated.Key);
        employee.IsActive.ShouldBeFalse();
        employee.TerminationReason.ShouldBe("Resigned");
        employee.DomainEvents.OfType<EmployeeTerminatedDomainEvent>().Count().ShouldBe(1);

        Should.Throw<InvalidOperationException>(() => employee.BindUser("user-999"));
        Should.Throw<InvalidOperationException>(() => employee.Activate());
    }

    private static Employee CreateSampleEmployee(DateTimeOffset? hireDate = null) =>
        Employee.Create(
            legalEntityRefId: "LE-001",
            employeeCode: "EMP-010",
            title: "Mr.",
            firstName: "John",
            lastName: "Doe",
            internationalTitle: "Mr.",
            internationalFirstName: "John",
            internationalLastName: "Doe",
            workEmail: "john.doe@example.com",
            employmentType: EmploymentType.FullTime.Key,
            status: EmployeeStatus.Active.Key,
            hireDate: hireDate ?? new DateTimeOffset(2026, 1, 1, 0, 0, 0, TimeSpan.Zero));
}

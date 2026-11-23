using Villsource.FSH.Modules.Employees.Contracts.Constants;
using Villsource.FSH.Modules.Employees.Domain.Contracts;
using Villsource.FSH.Modules.Employees.Domain.Contracts.Events;

namespace Villsource.FSH.Modules.Employees.Tests.Domain;

public sealed class ContractDomainTests
{
    [Fact]
    public void Create_Permanent_Contract_Should_Normalize_Fields_And_Emit_Events()
    {
        var start = new DateTimeOffset(2026, 3, 1, 0, 0, 0, TimeSpan.FromHours(7));
        var contract = EmploymentContract.Create(
            employeeId: Guid.CreateVersion7(),
            employeeRefId: "EMP-1",
            legalEntityRefId: "LE-1",
            contractNumber: " ctr-2026/001 ",
            contractType: "permanent",
            startDate: start,
            employmentId: Guid.CreateVersion7(),
            probationDays: 119,
            noticePeriodDays: 30,
            baseSalary: 85000m,
            currency: "thb",
            payFrequency: "monthly",
            workSchedule: "Mon-Fri 09:00-18:00",
            activateImmediately: true);

        contract.ContractNumber.ShouldBe("CTR-2026/001");
        contract.ContractType.ShouldBe(ContractType.Permanent.Key);
        contract.Status.ShouldBe(ContractStatus.Active.Key);
        contract.Currency.ShouldBe("THB");
        contract.PayFrequency.ShouldBe(PayFrequency.Monthly.Key);
        contract.IsActive.ShouldBeTrue();
        contract.DomainEvents.OfType<ContractCreatedDomainEvent>().Count().ShouldBe(1);
        contract.DomainEvents.OfType<ContractActivatedDomainEvent>().Count().ShouldBe(1);
    }

    [Fact]
    public void FixedTerm_Contract_Without_EndDate_Should_Throw()
    {
        Should.Throw<ArgumentException>(() =>
            EmploymentContract.Create(
                employeeId: Guid.CreateVersion7(),
                employeeRefId: "EMP-1",
                legalEntityRefId: "LE-1",
                contractNumber: "CTR-FT-01",
                contractType: ContractType.FixedTerm.Key,
                startDate: DateTimeOffset.UtcNow));
    }

    [Fact]
    public void Draft_Contract_Can_Activate_And_Terminate()
    {
        var start = new DateTimeOffset(2026, 1, 1, 0, 0, 0, TimeSpan.Zero);
        var contract = EmploymentContract.Create(
            employeeId: Guid.CreateVersion7(),
            employeeRefId: "EMP-1",
            legalEntityRefId: "LE-1",
            contractNumber: "CTR-DR-01",
            contractType: ContractType.Probation.Key,
            startDate: start,
            endDate: start.AddDays(119),
            activateImmediately: false);

        contract.Status.ShouldBe(ContractStatus.Draft.Key);
        contract.IsActive.ShouldBeFalse();

        contract.Activate(start.AddDays(-2));
        contract.Status.ShouldBe(ContractStatus.Active.Key);
        contract.IsActive.ShouldBeTrue();
        contract.SignedDate.ShouldBe(start.AddDays(-2));

        contract.Terminate(start.AddMonths(2), "Mutual agreement");
        contract.Status.ShouldBe(ContractStatus.Terminated.Key);
        contract.IsActive.ShouldBeFalse();
        contract.TerminationReason.ShouldBe("Mutual agreement");
        contract.DomainEvents.OfType<ContractTerminatedDomainEvent>().Count().ShouldBe(1);

        Should.Throw<InvalidOperationException>(() => contract.Activate());
    }
}

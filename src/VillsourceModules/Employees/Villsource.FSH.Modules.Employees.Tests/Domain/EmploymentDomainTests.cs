using Villsource.FSH.Modules.Employees.Contracts.Constants;
using Villsource.FSH.Modules.Employees.Domain.Employments;
using Villsource.FSH.Modules.Employees.Domain.Employments.Events;

namespace Villsource.FSH.Modules.Employees.Tests.Domain;

public sealed class EmploymentDomainTests
{
    [Fact]
    public void Create_Should_Normalize_And_Raise_AssignedEvent()
    {
        var employeeId = Guid.CreateVersion7();
        var from = new DateTimeOffset(2026, 2, 1, 9, 0, 0, TimeSpan.FromHours(7));

        var employment = Employment.Create(
            employeeId: employeeId,
            employeeRefId: "EMP-REF-1",
            positionRefId: "POS-REF-1",
            positionCode: " SWE-1 ",
            positionTitle: " Software Engineer ",
            legalEntityRefId: "LE-1",
            orgUnitRefId: "OU-1",
            assignmentType: "primary",
            isPrimary: true,
            effectiveFrom: from,
            ftePercentage: 100m,
            reason: "  Initial hire  ");

        employment.PositionCode.ShouldBe("SWE-1");
        employment.PositionTitle.ShouldBe("Software Engineer");
        employment.AssignmentType.ShouldBe(EmploymentAssignmentType.Primary.Key);
        employment.IsPrimary.ShouldBeTrue();
        employment.IsActive.ShouldBeTrue();
        employment.Reason.ShouldBe("Initial hire");
        employment.EffectiveFrom.Offset.ShouldBe(TimeSpan.Zero);
        employment.DomainEvents.OfType<EmploymentAssignedDomainEvent>().Count().ShouldBe(1);
    }

    [Fact]
    public void Acting_Employment_Cannot_Be_Primary_Or_Promoted_To_Primary()
    {
        var employeeId = Guid.CreateVersion7();
        var from = DateTimeOffset.UtcNow;

        Should.Throw<InvalidOperationException>(() =>
            Employment.Create(
                employeeId,
                "EMP-1",
                "POS-1",
                "MGR",
                "Manager",
                "LE-1",
                "OU-1",
                EmploymentAssignmentType.Acting.Key,
                isPrimary: true,
                effectiveFrom: from));

        var acting = Employment.Create(
            employeeId,
            "EMP-1",
            "POS-1",
            "MGR",
            "Manager",
            "LE-1",
            "OU-1",
            EmploymentAssignmentType.Acting.Key,
            isPrimary: false,
            effectiveFrom: from);

        Should.Throw<InvalidOperationException>(() => acting.PromoteToPrimary());
    }

    [Fact]
    public void End_Should_Deactivate_Clamp_EffectiveTo_And_Raise_EndedEvent()
    {
        var from = new DateTimeOffset(2026, 5, 10, 0, 0, 0, TimeSpan.Zero);
        var employment = Employment.Create(
            Guid.CreateVersion7(),
            "EMP-1",
            "POS-1",
            "DEV",
            "Developer",
            "LE-1",
            "OU-1",
            EmploymentAssignmentType.Primary.Key,
            true,
            from);

        employment.End(from.AddDays(-3), "Position closed");

        employment.IsActive.ShouldBeFalse();
        employment.EffectiveTo.ShouldBe(from);
        employment.Reason.ShouldBe("Position closed");
        employment.DomainEvents.OfType<EmploymentEndedDomainEvent>().Count().ShouldBe(1);
    }
}

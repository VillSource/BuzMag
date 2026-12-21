using Villsource.FSH.Modules.People.Contracts.Constants;
using Villsource.FSH.Modules.People.Domain.Persons;
using Villsource.FSH.Modules.People.Domain.WorkRelationships;

namespace Villsource.FSH.Modules.People.Tests.Domain;

public sealed class PeopleDomainAndBitemporalTests
{
    [Fact]
    public void Person_ChangeLegalName_Should_Split_NameSlices_And_Support_Past_Present_Future_Lookbacks()
    {
        var t0 = new DateTimeOffset(2025, 1, 1, 0, 0, 0, TimeSpan.Zero);
        var t1 = new DateTimeOffset(2026, 6, 1, 0, 0, 0, TimeSpan.Zero);
        var tFuture = new DateTimeOffset(2027, 3, 1, 0, 0, 0, TimeSpan.Zero);
        var nowClock = new DateTimeOffset(2026, 12, 17, 0, 0, 0, TimeSpan.Zero);

        var person = Person.Create(
            title: "นางสาว",
            firstName: "กมล",
            lastName: "ใจดี",
            internationalTitle: "Ms.",
            internationalFirstName: "Kamon",
            internationalLastName: "Jaidee",
            primaryWorkEmail: "kamon@example.com",
            effectiveFromUtc: t0);

        // Past/current marriage name change
        person.ChangeLegalName(
            title: "นาง",
            firstName: "กมล",
            middleName: null,
            lastName: "สุขสันต์",
            internationalTitle: "Mrs.",
            internationalFirstName: "Kamon",
            internationalMiddleName: null,
            internationalLastName: "Suksan",
            effectiveFromUtc: t1,
            reason: "Marriage",
            currentClockUtc: nowClock);

        // Future scheduled name change (should NOT overwrite current denormalized name before tFuture!)
        person.ChangeLegalName(
            title: "ดร.",
            firstName: "กมล",
            middleName: null,
            lastName: "สุขสันต์",
            internationalTitle: "Dr.",
            internationalFirstName: "Kamon",
            internationalMiddleName: null,
            internationalLastName: "Suksan",
            effectiveFromUtc: tFuture,
            reason: "Doctoral title",
            currentClockUtc: nowClock);

        person.InternationalFullName.ShouldBe("Mrs. Kamon Suksan");
        person.GetNameSliceAsOf(new DateTimeOffset(2025, 10, 1, 0, 0, 0, TimeSpan.Zero))!.InternationalFullName.ShouldBe("Ms. Kamon Jaidee");
        person.GetNameSliceAsOf(nowClock)!.InternationalFullName.ShouldBe("Mrs. Kamon Suksan");
        person.GetNameSliceAsOf(new DateTimeOffset(2027, 5, 1, 0, 0, 0, TimeSpan.Zero))!.InternationalFullName.ShouldBe("Dr. Kamon Suksan");
    }

    [Fact]
    public void WorkRelationship_Lifecycle_Should_Track_Bitemporal_Periods_And_Preserve_OriginalHireDate_On_Rehire()
    {
        var hireDate = new DateTimeOffset(2024, 1, 10, 0, 0, 0, TimeSpan.Zero);
        var probationConfirmDate = new DateTimeOffset(2024, 4, 10, 0, 0, 0, TimeSpan.Zero);
        var termDate = new DateTimeOffset(2025, 12, 31, 0, 0, 0, TimeSpan.Zero);
        var rehireDate = new DateTimeOffset(2026, 7, 1, 0, 0, 0, TimeSpan.Zero);
        var clock = new DateTimeOffset(2026, 12, 1, 0, 0, 0, TimeSpan.Zero);

        var wr = WorkRelationship.Hire(
            personId: Guid.CreateVersion7(),
            personRefId: "PER-001",
            legalEntityRefId: "LE-001",
            workerCode: "emp-001",
            workerType: WorkerType.Employee.Key,
            engagementCategory: EngagementCategory.FullTime.Key,
            hireDateUtc: hireDate,
            hasProbation: true,
            probationEndDateUtc: probationConfirmDate,
            currentClockUtc: hireDate);

        wr.WorkerCode.ShouldBe("EMP-001");
        wr.GetStatusAsOf(new DateTimeOffset(2024, 2, 1, 0, 0, 0, TimeSpan.Zero)).ShouldBe(WorkRelationshipStatus.Probation.Key);

        wr.ConfirmProbation("PER-001", probationConfirmDate, currentClockUtc: probationConfirmDate);
        wr.GetStatusAsOf(new DateTimeOffset(2024, 6, 1, 0, 0, 0, TimeSpan.Zero)).ShouldBe(WorkRelationshipStatus.Active.Key);

        wr.Terminate("PER-001", "user-1", termDate, TerminationCategory.VoluntaryResignation.Key, "New opportunity", isEligibleForRehire: true, currentClockUtc: termDate);
        wr.GetStatusAsOf(new DateTimeOffset(2026, 2, 1, 0, 0, 0, TimeSpan.Zero)).ShouldBe(WorkRelationshipStatus.Terminated.Key);

        wr.Rehire("PER-001", EngagementCategory.FullTime.Key, rehireDate, hasProbation: false, currentClockUtc: clock);

        wr.OriginalHireDate.ShouldBe(hireDate);
        wr.HireDate.ShouldBe(rehireDate);
        wr.CurrentStatus.ShouldBe(WorkRelationshipStatus.Active.Key);
        wr.GetStatusAsOf(new DateTimeOffset(2024, 2, 1, 0, 0, 0, TimeSpan.Zero)).ShouldBe(WorkRelationshipStatus.Probation.Key);
        wr.GetStatusAsOf(new DateTimeOffset(2026, 2, 1, 0, 0, 0, TimeSpan.Zero)).ShouldBe(WorkRelationshipStatus.Terminated.Key);
        wr.GetStatusAsOf(clock).ShouldBe(WorkRelationshipStatus.Active.Key);
    }

    [Fact]
    public void PositionAssignment_And_CostAllocation_Should_Enforce_Primary_Uniqueness_Acting_Rules_And_100Percent_Splits()
    {
        var hireDate = new DateTimeOffset(2025, 1, 1, 0, 0, 0, TimeSpan.Zero);
        var transferDate = new DateTimeOffset(2026, 1, 1, 0, 0, 0, TimeSpan.Zero);

        var wr = WorkRelationship.Hire(
            Guid.CreateVersion7(), "PER-01", "LE-01", "EMP-10",
            WorkerType.Employee.Key, EngagementCategory.FullTime.Key, hireDate, currentClockUtc: hireDate);

        var firstSeat = wr.AssignPosition(
            "PER-01", "OU-ENG", "POS-SWE-JR", "POS-SWE-JR", "Software Engineer",
            PositionAssignmentType.Primary.Key, isPrimary: true, effectiveFromUtc: hireDate, defaultCostCenterRefId: "CC-ENG");

        // Overlapping primary seat without transfer must throw
        Should.Throw<InvalidOperationException>(() =>
            wr.AssignPosition("PER-01", "OU-ENG", "POS-SWE-SR", "POS-SWE-SR", "Senior Engineer",
                PositionAssignmentType.Primary.Key, isPrimary: true, effectiveFromUtc: transferDate));

        // Acting seat cannot be primary and must not consume headcount
        Should.Throw<InvalidOperationException>(() =>
            wr.AssignPosition("PER-01", "OU-ENG", "POS-LEAD", "POS-LEAD", "Tech Lead",
                PositionAssignmentType.Acting.Key, isPrimary: true, effectiveFromUtc: transferDate));

        var actingSeat = wr.AssignPosition("PER-01", "OU-ENG", "POS-LEAD", "POS-LEAD", "Tech Lead",
            PositionAssignmentType.Acting.Key, isPrimary: false, effectiveFromUtc: transferDate);
        actingSeat.ConsumesHeadcount.ShouldBeFalse();

        // Atomic promotion/transfer hands off primary seat cleanly at transferDate
        var (closed, promoted) = wr.TransferPrimaryPosition(
            "PER-01", "OU-ENG", "POS-SWE-SR", "POS-SWE-SR", "Senior Engineer", transferDate, newDefaultCostCenterRefId: "CC-ENG");

        closed!.Id.ShouldBe(firstSeat.Id);
        closed.EffectiveTo.ShouldBe(transferDate);
        wr.GetPrimaryPositionAsOf(new DateTimeOffset(2025, 12, 31, 23, 59, 59, TimeSpan.Zero))!.PositionCode.ShouldBe("POS-SWE-JR");
        wr.GetPrimaryPositionAsOf(transferDate)!.PositionCode.ShouldBe("POS-SWE-SR");
        promoted.PositionCode.ShouldBe("POS-SWE-SR");

        // Cost allocation must sum to 100%
        Should.Throw<InvalidOperationException>(() =>
            wr.ScheduleCostAllocation("PER-01", hireDate, null, [("CC-1", "CC1", 60m), ("CC-2", "CC2", 30m)]));

        var sched1 = wr.ScheduleCostAllocation("PER-01", hireDate, null, [("CC-1", "CC1", 60m), ("CC-2", "CC2", 40m)]);
        var sched2 = wr.ScheduleCostAllocation("PER-01", transferDate, null, [("CC-1", "CC1", 25m), ("CC-2", "CC2", 75m)]);

        sched1.EffectiveTo.ShouldBe(transferDate);
        wr.GetCostAllocationAsOf(new DateTimeOffset(2025, 6, 1, 0, 0, 0, TimeSpan.Zero))!.ReferenceId.ShouldBe(sched1.ReferenceId);
        wr.GetCostAllocationAsOf(transferDate)!.ReferenceId.ShouldBe(sched2.ReferenceId);
    }
}

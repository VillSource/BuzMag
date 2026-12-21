using Elsa.Extensions;
using Elsa.Workflows;
using Elsa.Workflows.Management;
using Microsoft.Extensions.DependencyInjection;
using NSubstitute;
using Villsource.FSH.Modules.Organization.Contracts.Services;
using Villsource.FSH.Modules.Organization.Contracts.Services.Dtos;
using Villsource.FSH.Modules.People.Contracts.Constants;
using Villsource.FSH.Modules.People.Domain.Persons;
using Villsource.FSH.Modules.People.Domain.WorkRelationships;
using Villsource.FSH.Modules.People.Services;
using Villsource.FSH.Modules.People.Tests.Helpers;
using Villsource.FSH.Modules.People.Workflows;
using Villsource.FSH.Modules.People.Workflows.Activities;

namespace Villsource.FSH.Modules.People.Tests.Services;

public sealed class PeopleDirectoryCostingAndWorkflowTests
{
    private readonly PeopleTestContextFactory _factory = new();

    [Fact]
    public async Task PositionOccupancy_And_PeopleDirectoryService_Should_Bridge_ChainOfCommand_And_Exclude_Acting_From_Headcount()
    {
        await using var db = _factory.CreatePeopleContext();
        var hireDate = new DateTimeOffset(2025, 1, 1, 0, 0, 0, TimeSpan.Zero);

        var requester = Person.Create("Mr.", "Dev", "One", "Mr.", "Dev", "One", "dev1@example.com", userId: "user-dev", effectiveFromUtc: hireDate);
        var manager = Person.Create("Ms.", "Boss", "Lead", "Ms.", "Boss", "Lead", "boss@example.com", userId: "user-boss", effectiveFromUtc: hireDate);
        var actingDelegate = Person.Create("Mr.", "Act", "Sub", "Mr.", "Act", "Sub", "act@example.com", userId: "user-acting", effectiveFromUtc: hireDate);

        var wrReq = WorkRelationship.Hire(requester.Id, requester.ReferenceId, "LE-1", "EMP-01", WorkerType.Employee.Key, EngagementCategory.FullTime.Key, hireDate, currentClockUtc: hireDate);
        wrReq.AssignPosition(requester.ReferenceId, "OU-1", "POS-DEV", "POS-DEV", "Developer", PositionAssignmentType.Primary.Key, true, hireDate);

        var wrMgr = WorkRelationship.Hire(manager.Id, manager.ReferenceId, "LE-1", "EMP-02", WorkerType.Employee.Key, EngagementCategory.FullTime.Key, hireDate, currentClockUtc: hireDate);
        wrMgr.AssignPosition(manager.ReferenceId, "OU-1", "POS-MGR", "POS-MGR", "Engineering Manager", PositionAssignmentType.Primary.Key, true, hireDate);

        // Acting worker temporarily assigned to POS-MGR
        var wrAct = WorkRelationship.Hire(actingDelegate.Id, actingDelegate.ReferenceId, "LE-1", "EMP-03", WorkerType.Employee.Key, EngagementCategory.FullTime.Key, hireDate, currentClockUtc: hireDate);
        wrAct.AssignPosition(actingDelegate.ReferenceId, "OU-1", "POS-MGR", "POS-MGR", "Engineering Manager", PositionAssignmentType.Acting.Key, false, hireDate);

        await db.Persons.AddRangeAsync(requester, manager, actingDelegate);
        await db.WorkRelationships.AddRangeAsync(wrReq, wrMgr, wrAct);
        await db.SaveChangesAsync();

        // 1. Occupancy counts must count ONLY headcount-consuming primary/secondary seats (1 on POS-MGR, not 2!)
        var occupancy = new PositionOccupancyProvider(db);
        var counts = await occupancy.GetActiveOccupancyCountsAsync(["POS-DEV", "POS-MGR"], hireDate.AddMonths(1));
        counts["POS-DEV"].ShouldBe(1);
        counts["POS-MGR"].ShouldBe(1);

        // 2. Chain of command bridge resolves POS-DEV -> POS-MGR -> human approvers (user-boss & acting user-acting)
        var coc = Substitute.For<IChainOfCommandService>();
        var mgrPosNode = new ChainOfCommandPositionDto(
            "POS-MGR", "POS-MGR", "Manager", "Manager", "LE-1", "OU-1", "OU1", "Engineering",
            "MGR", "M1", 5, "MANAGEMENT", 500_000m, "THB", true, true, null, null);

        coc.ResolveEffectiveManagerAsync("POS-DEV", Arg.Any<string?>(), Arg.Any<bool>(), Arg.Any<bool>(), Arg.Any<DateTimeOffset?>(), Arg.Any<CancellationToken>())
            .Returns(new EffectiveManagerResolutionDto(1, ManagerResolutionSource.DirectReporting, mgrPosNode, mgrPosNode, false, null));

        var directory = new PeopleDirectoryService(db, coc);
        var resolved = await directory.ResolveEffectiveManagerByUserIdAsync("user-dev", asOfUtc: hireDate.AddMonths(1));

        resolved.ShouldNotBeNull();
        resolved.PrimaryApproverWorker.ShouldNotBeNull();
        resolved.PrimaryApproverWorker.UserId.ShouldBe("user-boss");
        resolved.EffectiveApproverWorkers.Count.ShouldBe(2);
    }

    [Fact]
    public async Task AddPeopleWorkflowsModule_Should_Register_All_People_Elsa_Activities()
    {
        var services = new ServiceCollection();
        services.AddLogging();
        services.AddElsa(elsa => elsa.AddPeopleWorkflowsModule());

        await using var sp = services.BuildServiceProvider();
        var populator = sp.GetRequiredService<IActivityRegistryPopulator>();
        await populator.PopulateRegistryAsync();

        var descriptors = sp.GetRequiredService<IActivityRegistry>().ListAll().ToList();
        descriptors.ShouldContain(d => d.TypeName == typeof(ResolvePersonByUserId).FullName);
        descriptors.ShouldContain(d => d.TypeName == typeof(ResolveEffectiveManagerApprover).FullName);
        descriptors.ShouldContain(d => d.TypeName == typeof(ResolveWorkerCostAllocations).FullName);
    }
}

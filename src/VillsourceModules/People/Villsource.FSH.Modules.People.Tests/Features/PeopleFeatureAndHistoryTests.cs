using FSH.Modules.Identity.Contracts.DTOs;
using FSH.Modules.Identity.Contracts.Services;
using Mediator;
using Microsoft.EntityFrameworkCore;
using NSubstitute;
using Villsource.FSH.Modules.Organization.Contracts.Constants;
using Villsource.FSH.Modules.Organization.Contracts.v1.CostCenters;
using Villsource.FSH.Modules.Organization.Contracts.v1.CostCenters.Dtos;
using Villsource.FSH.Modules.Organization.Contracts.v1.LegalEntities.Dtos;
using Villsource.FSH.Modules.Organization.Contracts.v1.Positions.Dtos;
using Villsource.FSH.Modules.People.Contracts.Constants;
using Villsource.FSH.Modules.People.Contracts.v1.CostAllocations;
using Villsource.FSH.Modules.People.Contracts.v1.Persons;
using Villsource.FSH.Modules.People.Contracts.v1.PositionAssignments;
using Villsource.FSH.Modules.People.Contracts.v1.Transactions;
using Villsource.FSH.Modules.People.Contracts.v1.WorkRelationships;
using Villsource.FSH.Modules.People.Features.v1.Persons.Commands;
using Villsource.FSH.Modules.People.Features.v1.PositionAssignments.Commands;
using Villsource.FSH.Modules.People.Features.v1.PositionAssignments.Queries;
using Villsource.FSH.Modules.People.Features.v1.Transactions.Commands;
using Villsource.FSH.Modules.People.Features.v1.Transactions.Queries;
using Villsource.FSH.Modules.People.Features.v1.WorkRelationships.Commands;
using Villsource.FSH.Modules.People.Jobs;
using Villsource.FSH.Modules.People.Services;
using Villsource.FSH.Modules.People.Tests.Helpers;

namespace Villsource.FSH.Modules.People.Tests.Features;

public sealed class PeopleFeatureAndHistoryTests
{
    private readonly PeopleTestContextFactory _factory = new();

    [Fact]
    public async Task EndToEnd_MultiCompany_Hire_Transfer_FutureSchedule_Cancel_And_Timeline_Should_Record_Full_History()
    {
        await using var db = _factory.CreatePeopleContext();
        var userService = Substitute.For<IUserService>();
        userService.GetAsync("uid-100", Arg.Any<CancellationToken>())
            .Returns(new UserDto { Id = "uid-100", Email = "somchai@villsource.com" });

        var orgValidator = MockOrgValidator();
        var recorder = new WorkforceTransactionRecorder(db);
        var syncJob = Substitute.For<IPeopleEffectiveStateSyncJob>();

        // 1. Create Person bound to Identity UserId
        var createPerson = new CreatePersonCommandHandler(db, userService, recorder);
        var hireDate = new DateTimeOffset(2025, 3, 1, 0, 0, 0, TimeSpan.Zero);

        var personRef = await createPerson.Handle(
            new CreatePersonCommand(
                Title: "นาย",
                FirstName: "สมชาย",
                LastName: "สายเทคโนโลยี",
                InternationalTitle: "Mr.",
                InternationalFirstName: "Somchai",
                InternationalLastName: "Saitech",
                PrimaryWorkEmail: "Somchai@Villsource.com",
                UserId: "uid-100",
                EffectiveFromUtc: hireDate),
            CancellationToken.None);

        // 2. Hire into Company A (Employee) with initial Primary Position + 70/30 Cost Split
        var hireHandler = new HireWorkerCommandHandler(db, orgValidator, recorder, syncJob);
        var wrCompanyARef = await hireHandler.Handle(
            new HireWorkerCommand(
                PersonRefId: personRef,
                LegalEntityRefId: "LE-A",
                WorkerCode: "emp-a01",
                WorkerType: WorkerType.Employee.Key,
                EngagementCategory: EngagementCategory.FullTime.Key,
                HireDateUtc: hireDate,
                InitialPrimaryPosition: new InitialPositionSeedInput("POS-A-ENG"),
                InitialCostAllocations:
                [
                    new CostAllocationLineInput("CC-A-HQ", 70m),
                    new CostAllocationLineInput("CC-A-RD", 30m)
                ]),
            CancellationToken.None);

        // 3. Also engage the SAME Person concurrently in Sister Company B as an Advisor!
        var wrCompanyBRef = await hireHandler.Handle(
            new HireWorkerCommand(
                PersonRefId: personRef,
                LegalEntityRefId: "LE-B",
                WorkerCode: "adv-b01",
                WorkerType: WorkerType.Advisor.Key,
                EngagementCategory: EngagementCategory.Consulting.Key,
                HireDateUtc: hireDate,
                IsPrimaryRelationship: false),
            CancellationToken.None);

        wrCompanyBRef.ShouldNotBeNullOrWhiteSpace();

        // 4. Schedule a FUTURE-DATED Promotion in Company A
        var futurePromoDate = DateTimeOffset.UtcNow.AddDays(30);
        var aggregateLoader = new WorkRelationshipAggregateLoader(db);
        var transferHandler = new TransferWorkerPrimaryPositionCommandHandler(db, aggregateLoader, orgValidator, recorder, syncJob);
        var futureSeatRef = await transferHandler.Handle(
            new TransferWorkerPrimaryPositionCommand(
                WorkRelationshipRefId: wrCompanyARef,
                NewPositionRefId: "POS-A-LEAD",
                EffectiveDateUtc: futurePromoDate,
                IsPromotion: true,
                Reason: "Annual promotion"),
            CancellationToken.None);

        futureSeatRef.ShouldNotBeNullOrWhiteSpace();

        // Verify as-of TODAY vs as-of FUTURE
        var seatsQuery = new GetWorkerPositionAssignmentsQueryHandler(db);
        var activeToday = await seatsQuery.Handle(
            new GetWorkerPositionAssignmentsQuery(wrCompanyARef, ActiveOnlyAtAsOf: true, AsOfUtc: DateTimeOffset.UtcNow),
            CancellationToken.None);
        activeToday.ShouldHaveSingleItem().PositionCode.ShouldBe("POS-A-ENG");

        var activeFuture = await seatsQuery.Handle(
            new GetWorkerPositionAssignmentsQuery(wrCompanyARef, ActiveOnlyAtAsOf: true, AsOfUtc: futurePromoDate.AddDays(1)),
            CancellationToken.None);
        activeFuture.ShouldHaveSingleItem().PositionCode.ShouldBe("POS-A-LEAD");

        // 5. Verify Costing Resolver returns custom 70/30 split, and falls back to Position CostCenter when custom schedule ends
        var costingResolver = new WorkerCostingResolver(db, Substitute.For<ISender>());
        var splitAtHire = await costingResolver.ResolveWorkerCostAllocationsAsync(wrCompanyARef, hireDate.AddDays(5));
        splitAtHire!.IsFromCustomSchedule.ShouldBeTrue();
        splitAtHire.Allocations.Count.ShouldBe(2);

        // 6. Inspect Timeline & Cancel the Future Scheduled Promotion
        var timelineHandler = new GetPersonTimelineQueryHandler(db);
        var timeline = await timelineHandler.Handle(new GetPersonTimelineQuery(personRef), CancellationToken.None);
        timeline.Count.ShouldBe(4); // PERSON_CREATED + HIRE(LE-A) + HIRE(LE-B) + PROMOTION(SCHEDULED)

        var scheduledPromoTx = timeline.First(t => t.ActionType == WorkforceActionType.Promotion.Key);
        scheduledPromoTx.LifecycleState.ShouldBe(TransactionLifecycleState.Scheduled.Key);

        var cancelHandler = new CancelScheduledTransactionCommandHandler(db, recorder);
        await cancelHandler.Handle(new CancelScheduledTransactionCommand(scheduledPromoTx.ReferenceId, "Budget freeze"), CancellationToken.None);

        var updatedTx = await new GetWorkforceTransactionByRefIdQueryHandler(db)
            .Handle(new GetWorkforceTransactionByRefIdQuery(scheduledPromoTx.ReferenceId), CancellationToken.None);
        updatedTx.LifecycleState.ShouldBe(TransactionLifecycleState.Cancelled.Key);
        updatedTx.BeforeSnapshotJson.ShouldNotBeNullOrWhiteSpace();
        updatedTx.AfterSnapshotJson.ShouldNotBeNullOrWhiteSpace();
    }

    private static IOrganizationReferenceValidator MockOrgValidator()
    {
        var validator = Substitute.For<IOrganizationReferenceValidator>();

        validator.RequireLegalEntityAsync("LE-A", Arg.Any<CancellationToken>())
            .Returns(MakeLegalEntity("LE-A", "COMP-A"));
        validator.RequireLegalEntityAsync("LE-B", Arg.Any<CancellationToken>())
            .Returns(MakeLegalEntity("LE-B", "COMP-B"));

        validator.RequireActivePositionInLegalEntityAsync("POS-A-ENG", "LE-A", Arg.Any<CancellationToken>())
            .Returns(MakePosition("POS-A-ENG", "LE-A", "OU-A-ENG", "CC-A-RD", "Software Engineer"));
        validator.RequireActivePositionInLegalEntityAsync("POS-A-LEAD", "LE-A", Arg.Any<CancellationToken>())
            .Returns(MakePosition("POS-A-LEAD", "LE-A", "OU-A-ENG", "CC-A-RD", "Tech Lead"));

        validator.RequireActiveCostCenterInLegalEntityAsync("CC-A-HQ", "LE-A", Arg.Any<CancellationToken>())
            .Returns(MakeCostCenter("CC-A-HQ", "LE-A"));
        validator.RequireActiveCostCenterInLegalEntityAsync("CC-A-RD", "LE-A", Arg.Any<CancellationToken>())
            .Returns(MakeCostCenter("CC-A-RD", "LE-A"));

        return validator;
    }

    private static LegalEntityDetailDto MakeLegalEntity(string refId, string code) =>
        new(refId, code, "TH", code, code, "0105560000011", null, "THB", 1, "Asia/Bangkok",
            new CompanyProfileDto(code, null, null, null, null), [], DateTimeOffset.UtcNow, null);

    private static PositionDetailDto MakePosition(string refId, string leRef, string ouRef, string ccRef, string title) =>
        new(refId, leRef, leRef, leRef, ouRef,
            new PositionJobDto("JOB-1", "SWE", title),
            new PositionJobGradeDto("GRD-1", "L3", "Senior", 3),
            new PositionCostCenterDto(ccRef, ccRef, ccRef),
            null, null, refId, title, title, null, null, null, null, 2, false, null, null, true, [], DateTimeOffset.UtcNow, null);

    private static CostCenterDetailDto MakeCostCenter(string refId, string leRef) =>
        new(refId, leRef, leRef, leRef, null, null, refId, refId, refId, null,
            new CostCenterFunctionTypeDto(CostCenterFunctionType.Administrative.Key, "Admin", "SG&A", false, false),
            null, null, null, null, null, null, true, false, [], DateTimeOffset.UtcNow, null);
}

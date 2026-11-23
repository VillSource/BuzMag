using FSH.Framework.Core.Exceptions;
using FSH.Modules.Identity.Contracts.DTOs;
using FSH.Modules.Identity.Contracts.Services;
using Mediator;
using Microsoft.EntityFrameworkCore;
using NSubstitute;
using Villsource.FSH.Exceptions;
using Villsource.FSH.Modules.Employees.Contracts.Constants;
using Villsource.FSH.Modules.Employees.Contracts.v1.Employees.Commands;
using Villsource.FSH.Modules.Employees.Features.v1.Employees.Commands;
using Villsource.FSH.Modules.Employees.Tests.Helpers;
using Villsource.FSH.Modules.Organization.Contracts.v1.LegalEntities.Dtos;
using Villsource.FSH.Modules.Organization.Contracts.v1.LegalEntities.Queries;

namespace Villsource.FSH.Modules.Employees.Tests.Features;

public sealed class EmployeeCommandHandlerTests
{
    private readonly EmployeesTestContextFactory _factory = new();

    [Fact]
    public async Task CreateEmployee_Should_Validate_LegalEntity_And_UserId_And_Persist()
    {
        await using var db = _factory.CreateEmployeesContext();
        var sender = MockLegalEntitySender("LE-001");
        var userService = Substitute.For<IUserService>();
        userService.GetAsync("user-001", Arg.Any<CancellationToken>())
            .Returns(new UserDto { Id = "user-001", Email = "alice@example.com" });

        var handler = new CreateEmployeeCommandHandler(db, sender, userService);

        var refId = await handler.Handle(
            new CreateEmployeeCommand(
                LegalEntityRefId: "LE-001",
                EmployeeCode: "emp-001",
                Title: "Ms.",
                FirstName: "Alice",
                LastName: "Smith",
                InternationalTitle: "Ms.",
                InternationalFirstName: "Alice",
                InternationalLastName: "Smith",
                WorkEmail: "Alice@Example.com",
                EmploymentType: EmploymentType.FullTime.Key,
                Status: EmployeeStatus.Active.Key,
                HireDate: DateTimeOffset.UtcNow,
                UserId: "user-001"),
            CancellationToken.None);

        refId.ShouldNotBeNullOrWhiteSpace();
        var saved = await db.Employees.FirstAsync(e => e.ReferenceId == refId);
        saved.EmployeeCode.ShouldBe("EMP-001");
        saved.UserId.ShouldBe("user-001");
    }

    [Fact]
    public async Task CreateEmployee_Should_Throw_Conflict_When_UserId_Already_Bound()
    {
        await using var db = _factory.CreateEmployeesContext();
        var sender = MockLegalEntitySender("LE-001");
        var userService = Substitute.For<IUserService>();
        userService.GetAsync("user-001", Arg.Any<CancellationToken>())
            .Returns(new UserDto { Id = "user-001" });

        var handler = new CreateEmployeeCommandHandler(db, sender, userService);

        await handler.Handle(
            new CreateEmployeeCommand(
                "LE-001", "EMP-001", "Mr.", "Bob", "Lee", "Mr.", "Bob", "Lee",
                "bob@example.com", EmploymentType.FullTime.Key, EmployeeStatus.Active.Key,
                DateTimeOffset.UtcNow, UserId: "user-001"),
            CancellationToken.None);

        await Should.ThrowAsync<ConflictException>(async () =>
            await handler.Handle(
                new CreateEmployeeCommand(
                    "LE-001", "EMP-002", "Mr.", "Tom", "Lee", "Mr.", "Tom", "Lee",
                    "tom@example.com", EmploymentType.FullTime.Key, EmployeeStatus.Active.Key,
                    DateTimeOffset.UtcNow, UserId: "user-001"),
                CancellationToken.None));
    }

    [Fact]
    public async Task BindAndUnbindUser_Should_Enforce_Uniqueness_And_Validate_IdentityUser()
    {
        await using var db = _factory.CreateEmployeesContext();
        var sender = MockLegalEntitySender("LE-001");
        var userService = Substitute.For<IUserService>();
        userService.GetAsync("user-1", Arg.Any<CancellationToken>())
            .Returns(new UserDto { Id = "user-1" });
        userService.GetAsync("missing-user", Arg.Any<CancellationToken>())
            .Returns<UserDto>(_ => throw new NotFoundException("User not found"));

        var createHandler = new CreateEmployeeCommandHandler(db, sender, userService);
        var emp1Ref = await createHandler.Handle(
            new CreateEmployeeCommand(
                "LE-001", "EMP-1", "Mr.", "A", "B", "Mr.", "A", "B",
                "a@example.com", EmploymentType.FullTime.Key, EmployeeStatus.Active.Key, DateTimeOffset.UtcNow),
            CancellationToken.None);
        var emp2Ref = await createHandler.Handle(
            new CreateEmployeeCommand(
                "LE-001", "EMP-2", "Mr.", "C", "D", "Mr.", "C", "D",
                "c@example.com", EmploymentType.FullTime.Key, EmployeeStatus.Active.Key, DateTimeOffset.UtcNow),
            CancellationToken.None);

        var bindHandler = new BindEmployeeUserCommandHandler(db, userService);
        var unbindHandler = new UnbindEmployeeUserCommandHandler(db);

        await Should.ThrowAsync<NotFoundException>(async () =>
            await bindHandler.Handle(new BindEmployeeUserCommand(emp1Ref, "missing-user"), CancellationToken.None));

        await bindHandler.Handle(new BindEmployeeUserCommand(emp1Ref, "user-1"), CancellationToken.None);

        await Should.ThrowAsync<ConflictException>(async () =>
            await bindHandler.Handle(new BindEmployeeUserCommand(emp2Ref, "user-1"), CancellationToken.None));

        await unbindHandler.Handle(new UnbindEmployeeUserCommand(emp1Ref), CancellationToken.None);
        await bindHandler.Handle(new BindEmployeeUserCommand(emp2Ref, "user-1"), CancellationToken.None);

        var emp2 = await db.Employees.FirstAsync(e => e.ReferenceId == emp2Ref);
        emp2.UserId.ShouldBe("user-1");
    }

    private static ISender MockLegalEntitySender(string legalEntityRefId)
    {
        var sender = Substitute.For<ISender>();
        sender.Send(Arg.Is<GetLegalEntityByRefIdQuery>(q => q.RefId == legalEntityRefId), Arg.Any<CancellationToken>())
            .Returns(new LegalEntityDetailDto(
                RefId: legalEntityRefId,
                Code: "TH-CORP",
                CountryCode: "TH",
                LegalName: "Test Corp",
                InternationalName: "Test Corp",
                TaxId: "0105560012345",
                RegistrationNumber: null,
                BaseCurrency: "THB",
                FiscalYearStartMonth: 1,
                TimeZoneId: "Asia/Bangkok",
                Profile: new CompanyProfileDto(null, null, null, null, null),
                Branches: [],
                CreatedOnUtc: DateTimeOffset.UtcNow,
                LastModifiedOnUtc: null));
        return sender;
    }
}

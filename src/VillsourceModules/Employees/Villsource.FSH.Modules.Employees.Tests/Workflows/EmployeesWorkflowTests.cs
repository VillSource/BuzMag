using Elsa.Extensions;
using Elsa.Workflows;
using Elsa.Workflows.Management;
using Elsa.Workflows.Models;
using Microsoft.Extensions.DependencyInjection;
using NSubstitute;
using Villsource.FSH.Modules.Employees.Contracts.Services;
using Villsource.FSH.Modules.Employees.Contracts.Services.Dtos;
using Villsource.FSH.Modules.Employees.Workflows;
using Villsource.FSH.Modules.Employees.Workflows.Activities;
using Villsource.FSH.Modules.Employees.Workflows.Constants;
using Villsource.FSH.Modules.Organization.Contracts.Services.Dtos;
using Villsource.Modules.Elsa.Core;

namespace Villsource.FSH.Modules.Employees.Tests.Workflows;

public sealed class EmployeesWorkflowTests
{
    [Fact]
    public async Task AddEmployeesWorkflowsModule_Should_Register_All_Activities()
    {
        var directoryService = Substitute.For<IEmployeeDirectoryService>();
        await using var sp = BuildProvider(directoryService);

        var populator = sp.GetRequiredService<IActivityRegistryPopulator>();
        await populator.PopulateRegistryAsync();
        var registry = sp.GetRequiredService<IActivityRegistry>();

        var descriptors = registry.ListAll()
            .Where(d => string.Equals(d.Category, EmployeesActivityConstants.Category, StringComparison.Ordinal))
            .ToList();

        descriptors.ShouldContain(d => d.TypeName == typeof(GetEmployeeByUserId).FullName);
        descriptors.ShouldContain(d => d.TypeName == typeof(GetEmployeeByRefId).FullName);
        descriptors.ShouldContain(d => d.TypeName == typeof(GetPositionIncumbents).FullName);
        descriptors.ShouldContain(d => d.TypeName == typeof(ResolveEmployeeEffectiveManager).FullName);
        descriptors.ShouldContain(d => d.TypeName == typeof(ResolveEmployeeApprovalChain).FullName);
        descriptors.ShouldContain(d => d.TypeName == typeof(ResolveEmployeeManagerByApprovalLimit).FullName);
        descriptors.ShouldContain(d => d.TypeName == typeof(GetEmployeeDirectReports).FullName);
    }

    [Fact]
    public async Task GetEmployeeByUserId_And_ResolveEmployeeEffectiveManager_Should_Set_Outputs()
    {
        var empDto = SampleEmployee("EMP-1", "uid-1", "POS-DEV");
        var mgrDto = SampleEmployee("EMP-2", "uid-mgr", "POS-MGR");
        var mgrPos = new ChainOfCommandPositionDto(
            "POS-MGR", "MGR", "Manager", "Manager", "LE-1", "OU-1", "ENG", "Engineering",
            "JOB", "G4", 4, "MANAGEMENT", 100_000m, "THB", true, true, null, null);

        var directoryService = Substitute.For<IEmployeeDirectoryService>();
        directoryService.GetByUserIdAsync("uid-1", Arg.Any<CancellationToken>()).Returns(empDto);
        directoryService.ResolveEffectiveManagerByUserIdAsync("uid-1", null, true, true, null, Arg.Any<CancellationToken>())
            .Returns(new EmployeeManagerResolutionDto(
                ManagerResolutionSource.DirectReporting,
                false,
                mgrPos,
                mgrPos,
                [mgrDto]));

        await using var sp = BuildProvider(directoryService);
        await using var scope = sp.CreateAsyncScope();
        var runner = scope.ServiceProvider.GetRequiredService<IWorkflowRunner>();

        var lookupActivity = new GetEmployeeByUserId { Id = "lookup", TargetUserId = new Input<string>("uid-1") };
        var lookupResult = await runner.RunAsync(lookupActivity);
        var register1 = lookupResult.WorkflowExecutionContext.GetActivityOutputRegister();
        register1.FindOutputByActivityId("lookup", nameof(GetEmployeeByUserId.UserId)).ShouldBe("uid-1");
        register1.FindOutputByActivityId("lookup", nameof(GetEmployeeByUserId.PrimaryPositionRefId)).ShouldBe("POS-DEV");

        var resolveActivity = new ResolveEmployeeEffectiveManager { Id = "resolve-mgr", UserId = new Input<string?>("uid-1") };
        var resolveResult = await runner.RunAsync(resolveActivity);
        var register2 = resolveResult.WorkflowExecutionContext.GetActivityOutputRegister();
        register2.FindOutputByActivityId("resolve-mgr", nameof(ResolveEmployeeEffectiveManager.FirstManagerUserId)).ShouldBe("uid-mgr");
    }

    private static ServiceProvider BuildProvider(IEmployeeDirectoryService directoryService)
    {
        var services = new ServiceCollection();
        services.AddLogging();
        services.AddScoped(_ => directoryService);
        services.AddElsa(elsa =>
        {
            elsa.AddCoreWorkflowsModule();
            elsa.AddEmployeesWorkflowsModule();
        });
        return services.BuildServiceProvider();
    }

    private static EmployeeDirectoryItemDto SampleEmployee(string refId, string userId, string posRefId) =>
        new(refId, $"CODE-{refId}", "LE-1", userId, "Mr.", "First", null, "Last",
            "Mr.", "First", null, "Last", null, $"{refId}@example.com", null, null,
            "ACTIVE", "FULL_TIME", true, posRefId, "POS", "Title", "OU-1");
}

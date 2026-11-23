using Elsa.Extensions;
using Elsa.Features.Services;
using Villsource.FSH.Modules.Employees.Contracts.Services.Dtos;
using Villsource.FSH.Modules.Employees.Workflows.Constants;

namespace Villsource.FSH.Modules.Employees.Workflows;

public static class Extension
{
    public static IModule AddEmployeesWorkflowsModule(this IModule elsa)
    {
        ArgumentNullException.ThrowIfNull(elsa);

        elsa.AddVariableTypeAndAlias<EmployeeDirectoryItemDto>(nameof(EmployeeDirectoryItemDto), EmployeesActivityConstants.Category);
        elsa.AddVariableTypeAndAlias<PositionIncumbentDto>(nameof(PositionIncumbentDto), EmployeesActivityConstants.Category);
        elsa.AddVariableTypeAndAlias<EmployeeManagerResolutionDto>(nameof(EmployeeManagerResolutionDto), EmployeesActivityConstants.Category);
        elsa.AddVariableTypeAndAlias<EmployeeApprovalStepDto>(nameof(EmployeeApprovalStepDto), EmployeesActivityConstants.Category);

        elsa.AddWorkflowsFrom<EmployeesWorkflowMarker>();
        elsa.AddActivitiesFrom<EmployeesWorkflowMarker>();

        return elsa;
    }
}

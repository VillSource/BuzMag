using Elsa.Extensions;
using Elsa.Features.Services;
using Villsource.FSH.Modules.People.Contracts.Services.Dtos;
using Villsource.FSH.Modules.People.Workflows.Constants;

namespace Villsource.FSH.Modules.People.Workflows;

public static class Extension
{
    public static IModule AddPeopleWorkflowsModule(this IModule elsa)
    {
        ArgumentNullException.ThrowIfNull(elsa);

        elsa.AddVariableTypeAndAlias<PersonDirectoryDto>(nameof(PersonDirectoryDto), PeopleActivityConstants.Category);
        elsa.AddVariableTypeAndAlias<WorkerDirectoryDto>(nameof(WorkerDirectoryDto), PeopleActivityConstants.Category);
        elsa.AddVariableTypeAndAlias<WorkerSeatSummaryDto>(nameof(WorkerSeatSummaryDto), PeopleActivityConstants.Category);
        elsa.AddVariableTypeAndAlias<PositionIncumbentWorkerDto>(nameof(PositionIncumbentWorkerDto), PeopleActivityConstants.Category);
        elsa.AddVariableTypeAndAlias<ResolvedHumanApproverDto>(nameof(ResolvedHumanApproverDto), PeopleActivityConstants.Category);
        elsa.AddVariableTypeAndAlias<ResolvedHumanApprovalStepDto>(nameof(ResolvedHumanApprovalStepDto), PeopleActivityConstants.Category);
        elsa.AddVariableTypeAndAlias<WorkerEffectiveCostingDto>(nameof(WorkerEffectiveCostingDto), PeopleActivityConstants.Category);
        elsa.AddVariableTypeAndAlias<EffectiveCostAllocationLineDto>(nameof(EffectiveCostAllocationLineDto), PeopleActivityConstants.Category);

        elsa.AddWorkflowsFrom<PeopleWorkflowMarker>();
        elsa.AddActivitiesFrom<PeopleWorkflowMarker>();

        return elsa;
    }
}

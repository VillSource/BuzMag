using Elsa.Extensions;
using Elsa.Features.Services;
using Elsa.Workflows;
using Microsoft.Extensions.DependencyInjection;
using Villsource.BuzMag.Approval.Contracts.Dtos;
using Villsource.BuzMag.Approval.Contracts.Services;
using Villsource.BuzMag.Approval.Workflows.Constants;
using Villsource.BuzMag.Approval.Workflows.UIHandlers;

namespace Villsource.BuzMag.Approval.Workflows;

public static class Extension
{
    public static IModule AddApprovalWorkflowsModule(this IModule elsa)
    {
        ArgumentNullException.ThrowIfNull(elsa);

        elsa.AddVariableTypeAndAlias<ApproverTargetDto>(nameof(ApproverTargetDto), ApprovalActivityConstants.Category);
        elsa.AddVariableTypeAndAlias<ApprovalExecutionContextDto>(nameof(ApprovalExecutionContextDto), ApprovalActivityConstants.Category);
        elsa.AddVariableTypeAndAlias<ApprovalResumeStimulus>(nameof(ApprovalResumeStimulus), ApprovalActivityConstants.Category);

        elsa.Services.AddScoped<IPropertyUIHandler, AwaitReviewModeOptionsProvider>();
        elsa.Services.AddScoped<IPropertyUIHandler, ParallelReviewRuleOptionsProvider>();
        elsa.Services.AddNotificationHandlersFrom<ApprovalWorkflowMarker>();

        elsa.AddActivitiesFrom<ApprovalWorkflowMarker>();
        elsa.AddWorkflowsFrom<ApprovalWorkflowMarker>();

        return elsa;
    }
}

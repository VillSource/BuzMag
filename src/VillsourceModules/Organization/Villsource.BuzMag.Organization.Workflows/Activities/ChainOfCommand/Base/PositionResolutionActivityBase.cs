using Elsa.Workflows;
using Villsource.BuzMag.Organization.Contracts.Services.Dtos;
using Villsource.BuzMag.Elsa.Core.Activities.Base;

namespace Villsource.BuzMag.Organization.Workflows.Activities.ChainOfCommand.Base;

/// <summary>
/// Base activity for single-position chain of command resolvers returning <see cref="ChainOfCommandPositionDto"/>.
/// </summary>
public abstract class PositionResolutionActivityBase : ObjectActivityBase<ChainOfCommandPositionDto>
{
    protected void SetOutputs(ActivityExecutionContext context, ChainOfCommandPositionDto? position)
    {
        SetObjectResult(context, position);
    }
}

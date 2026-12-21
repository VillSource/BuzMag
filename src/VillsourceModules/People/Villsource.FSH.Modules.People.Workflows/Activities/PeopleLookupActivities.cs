using Elsa.Extensions;
using Elsa.Workflows;
using Elsa.Workflows.Attributes;
using Elsa.Workflows.Models;
using Elsa.Workflows.UIHints;
using Villsource.FSH.Modules.People.Contracts.Services;
using Villsource.FSH.Modules.People.Contracts.Services.Dtos;
using Villsource.FSH.Modules.People.Workflows.Activities.Base;
using Villsource.FSH.Modules.People.Workflows.Constants;
using Villsource.Modules.Elsa.Core.Activities.Base;
using Villsource.Modules.Elsa.Core.Helpers;

namespace Villsource.FSH.Modules.People.Workflows.Activities;

[Activity(
    Category = PeopleActivityConstants.Category,
    Version = 1,
    DisplayName = "Resolve Person By User ID",
    Description = "Resolves a workforce person profile and active work relationships from an Identity User ID."
)]
public sealed class ResolvePersonByUserId : PersonResolutionActivityBase
{
    [Input(DisplayName = "User ID", UIHint = InputUIHints.SingleLine)]
    public Input<string> TargetUserId { get; set; } = default!;

    [Input(DisplayName = "As Of (UTC)", UIHint = InputUIHints.SingleLine)]
    public Input<DateTimeOffset?> AsOfUtc { get; set; } = default!;

    protected override async ValueTask ExecuteAsync(ActivityExecutionContext context)
    {
        ArgumentNullException.ThrowIfNull(context);
        var service = context.GetRequiredService<IPeopleDirectoryService>();
        var userId = WorkflowJsonHelper.RequireNonEmpty(TargetUserId.GetOrDefault(context), nameof(TargetUserId));
        var asOf = AsOfUtc.GetOrDefault(context);

        var result = await service.GetPersonByUserIdAsync(userId, asOf, context.CancellationToken).ConfigureAwait(false);
        SetOutputs(context, result);
    }
}

[Activity(
    Category = PeopleActivityConstants.Category,
    Version = 1,
    DisplayName = "Resolve Person By Ref ID",
    Description = "Resolves a workforce person profile and active work relationships from a Person Reference ID."
)]
public sealed class ResolvePersonByRefId : PersonResolutionActivityBase
{
    [Input(DisplayName = "Person Ref ID", UIHint = InputUIHints.SingleLine)]
    public Input<string> PersonRefId { get; set; } = default!;

    [Input(DisplayName = "As Of (UTC)", UIHint = InputUIHints.SingleLine)]
    public Input<DateTimeOffset?> AsOfUtc { get; set; } = default!;

    protected override async ValueTask ExecuteAsync(ActivityExecutionContext context)
    {
        ArgumentNullException.ThrowIfNull(context);
        var service = context.GetRequiredService<IPeopleDirectoryService>();
        var personRef = WorkflowJsonHelper.RequireNonEmpty(PersonRefId.GetOrDefault(context), nameof(PersonRefId));
        var asOf = AsOfUtc.GetOrDefault(context);

        var result = await service.GetPersonByRefIdAsync(personRef, asOf, context.CancellationToken).ConfigureAwait(false);
        SetOutputs(context, result);
    }
}

[Activity(
    Category = PeopleActivityConstants.Category,
    Version = 1,
    DisplayName = "Resolve Worker By Code",
    Description = "Resolves a per-company worker profile by Legal Entity Ref ID and Worker Code."
)]
public sealed class ResolveWorkerByCode : WorkerResolutionActivityBase
{
    [Input(DisplayName = "Legal Entity Ref ID", UIHint = InputUIHints.SingleLine)]
    public Input<string> LegalEntityRefId { get; set; } = default!;

    [Input(DisplayName = "Worker Code", UIHint = InputUIHints.SingleLine)]
    public Input<string> WorkerCode { get; set; } = default!;

    [Input(DisplayName = "As Of (UTC)", UIHint = InputUIHints.SingleLine)]
    public Input<DateTimeOffset?> AsOfUtc { get; set; } = default!;

    protected override async ValueTask ExecuteAsync(ActivityExecutionContext context)
    {
        ArgumentNullException.ThrowIfNull(context);
        var service = context.GetRequiredService<IPeopleDirectoryService>();
        var leRef = WorkflowJsonHelper.RequireNonEmpty(LegalEntityRefId.GetOrDefault(context), nameof(LegalEntityRefId));
        var code = WorkflowJsonHelper.RequireNonEmpty(WorkerCode.GetOrDefault(context), nameof(WorkerCode));
        var asOf = AsOfUtc.GetOrDefault(context);

        var result = await service.GetWorkerByCodeAsync(leRef, code, asOf, context.CancellationToken).ConfigureAwait(false);
        SetOutputs(context, result);
    }
}

[Activity(
    Category = PeopleActivityConstants.Category,
    Version = 1,
    DisplayName = "Get Position Incumbent Workers",
    Description = "Resolves active workers (and their Identity User IDs) occupying an Organization Position at asOfUtc."
)]
public sealed class GetPositionIncumbentWorkers : WorkerListResolutionActivityBase
{
    [Input(DisplayName = "Position Ref ID", UIHint = InputUIHints.SingleLine)]
    public Input<string> PositionRefId { get; set; } = default!;

    [Input(DisplayName = "Include Acting", DefaultValue = false)]
    public Input<bool> IncludeActing { get; set; } = new(false);

    [Input(DisplayName = "As Of (UTC)", UIHint = InputUIHints.SingleLine)]
    public Input<DateTimeOffset?> AsOfUtc { get; set; } = default!;

    protected override async ValueTask ExecuteAsync(ActivityExecutionContext context)
    {
        ArgumentNullException.ThrowIfNull(context);
        var service = context.GetRequiredService<IPeopleDirectoryService>();
        var posRef = WorkflowJsonHelper.RequireNonEmpty(PositionRefId.GetOrDefault(context), nameof(PositionRefId));
        var includeActing = IncludeActing.GetOrDefault(context);
        var asOf = AsOfUtc.GetOrDefault(context);

        var incumbents = await service
            .GetPositionIncumbentsAsync(posRef, includeActing, asOf, context.CancellationToken)
            .ConfigureAwait(false);

        SetOutputs(context, incumbents.Select(i => i.Worker).ToList());
    }
}

[Activity(
    Category = PeopleActivityConstants.Category,
    Version = 1,
    DisplayName = "Resolve Worker Cost Allocations",
    Description = "Resolves effective Cost Center percentage allocations for a worker at asOfUtc (with automatic primary Position fallback)."
)]
public sealed class ResolveWorkerCostAllocations : ObjectActivityBase<WorkerEffectiveCostingDto>
{
    [Input(DisplayName = "Work Relationship Ref ID", UIHint = InputUIHints.SingleLine)]
    public Input<string> WorkRelationshipRefId { get; set; } = default!;

    [Input(DisplayName = "As Of (UTC)", UIHint = InputUIHints.SingleLine)]
    public Input<DateTimeOffset?> AsOfUtc { get; set; } = default!;

    protected override async ValueTask ExecuteAsync(ActivityExecutionContext context)
    {
        ArgumentNullException.ThrowIfNull(context);
        var resolver = context.GetRequiredService<IWorkerCostingResolver>();
        var wrRef = WorkflowJsonHelper.RequireNonEmpty(WorkRelationshipRefId.GetOrDefault(context), nameof(WorkRelationshipRefId));
        var asOf = AsOfUtc.GetOrDefault(context);

        var result = await resolver
            .ResolveWorkerCostAllocationsAsync(wrRef, asOf, context.CancellationToken)
            .ConfigureAwait(false);

        SetObjectResult(context, result);
    }
}

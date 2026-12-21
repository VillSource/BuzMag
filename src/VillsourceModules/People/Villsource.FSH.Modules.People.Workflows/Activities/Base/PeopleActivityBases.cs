using Elsa.Extensions;
using Elsa.Workflows;
using Elsa.Workflows.Attributes;
using Elsa.Workflows.Models;
using Villsource.FSH.Modules.Organization.Contracts.Services.Dtos;
using Villsource.FSH.Modules.People.Contracts.Services.Dtos;
using Villsource.Modules.Elsa.Core.Activities.Base;

namespace Villsource.FSH.Modules.People.Workflows.Activities.Base;

public abstract class PersonResolutionActivityBase : ObjectActivityBase<PersonDirectoryDto>
{
    [Output(Description = "Identity UserId bound to the person (string?), or null.")]
    public Output<string?> UserId { get; set; } = default!;

    [Output(Description = "Primary Position RefId currently occupied by the person (string?), or null.")]
    public Output<string?> PrimaryPositionRefId { get; set; } = default!;

    protected void SetOutputs(ActivityExecutionContext context, PersonDirectoryDto? person)
    {
        SetObjectResult(context, person);
        UserId.Set(context, person?.UserId);
        PrimaryPositionRefId.Set(context, person?.PrimarySeat?.PositionRefId);
    }
}

public abstract class WorkerResolutionActivityBase : ObjectActivityBase<WorkerDirectoryDto>
{
    [Output(Description = "Identity UserId bound to the worker's person profile (string?), or null.")]
    public Output<string?> UserId { get; set; } = default!;

    [Output(Description = "Primary Position RefId of the worker (string?), or null.")]
    public Output<string?> PrimaryPositionRefId { get; set; } = default!;

    protected void SetOutputs(ActivityExecutionContext context, WorkerDirectoryDto? worker)
    {
        SetObjectResult(context, worker);
        UserId.Set(context, worker?.UserId);
        PrimaryPositionRefId.Set(context, worker?.PrimarySeat?.PositionRefId);
    }
}

public abstract class WorkerListResolutionActivityBase : ListActivityBase<WorkerDirectoryDto>
{
    [Output(Description = "First worker in the resolved list (WorkerDirectoryDto?), or null when empty.")]
    public Output<WorkerDirectoryDto?> FirstWorker { get; set; } = default!;

    [Output(Description = "Distinct non-null Identity UserIds across all resolved workers.")]
    public Output<IReadOnlyList<string>> UserIds { get; set; } = default!;

    protected void SetOutputs(ActivityExecutionContext context, IReadOnlyList<WorkerDirectoryDto> workers)
    {
        ArgumentNullException.ThrowIfNull(workers);

        SetListResult(context, workers);
        FirstWorker.Set(context, workers.Count > 0 ? workers[0] : null);
        UserIds.Set(
            context,
            workers
                .Where(w => !string.IsNullOrWhiteSpace(w.UserId))
                .Select(w => w.UserId!)
                .Distinct(StringComparer.Ordinal)
                .ToList());
    }
}

public abstract class HumanApproverResolutionActivityBase : ObjectActivityBase<ResolvedHumanApproverDto>
{
    [Output(Description = "Effective approver Position node from Organization Chain of Command.")]
    public Output<ChainOfCommandPositionDto?> EffectiveApproverPosition { get; set; } = default!;

    [Output(Description = "Primary approver worker occupying the effective manager seat (WorkerDirectoryDto?), or null.")]
    public Output<WorkerDirectoryDto?> PrimaryApproverWorker { get; set; } = default!;

    [Output(Description = "Identity UserId of the primary effective approver (string?), or null.")]
    public Output<string?> PrimaryApproverUserId { get; set; } = default!;

    [Output(Description = "All distinct non-null Identity UserIds of active approver workers on the effective seat.")]
    public Output<IReadOnlyList<string>> ApproverUserIds { get; set; } = default!;

    [Output(Description = "True when an active PositionDelegation substituted the nominal manager.")]
    public Output<bool> IsDelegated { get; set; } = default!;

    protected void SetOutputs(ActivityExecutionContext context, ResolvedHumanApproverDto? resolution)
    {
        SetObjectResult(context, resolution);
        EffectiveApproverPosition.Set(context, resolution?.EffectiveApproverPosition);
        PrimaryApproverWorker.Set(context, resolution?.PrimaryApproverWorker);
        PrimaryApproverUserId.Set(context, resolution?.PrimaryApproverWorker?.UserId);

        var workers = resolution?.EffectiveApproverWorkers ?? [];
        ApproverUserIds.Set(
            context,
            workers
                .Where(w => !string.IsNullOrWhiteSpace(w.UserId))
                .Select(w => w.UserId!)
                .Distinct(StringComparer.Ordinal)
                .ToList());

        IsDelegated.Set(context, resolution?.IsDelegated ?? false);
    }
}

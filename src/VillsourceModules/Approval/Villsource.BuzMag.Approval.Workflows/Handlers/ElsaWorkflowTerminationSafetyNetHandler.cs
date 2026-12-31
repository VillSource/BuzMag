using Elsa.Mediator.Contracts;
using Elsa.Workflows;
using Elsa.Workflows.Management.Entities;
using Elsa.Workflows.Management.Notifications;
using Elsa.Workflows.Notifications;
using Elsa.Workflows.State;
using Microsoft.Extensions.DependencyInjection;
using Villsource.BuzMag.Approval.Contracts.Services;

namespace Villsource.BuzMag.Approval.Workflows.Handlers;

/// <summary>
/// Safety-net listener that finalizes an <c>ApprovalDocument</c> as Faulted or Cancelled when its
/// backing Elsa workflow terminates unexpectedly without reaching <c>CompleteApproval</c>.
/// </summary>
public sealed class ElsaWorkflowTerminationSafetyNetHandler(IServiceScopeFactory scopeFactory)
    : INotificationHandler<WorkflowInstanceSaved>,
      INotificationHandler<WorkflowFinished>
{
    public async Task HandleAsync(WorkflowInstanceSaved notification, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(notification);

        WorkflowInstance instance = notification.WorkflowInstance;
        if (instance.SubStatus is not (WorkflowSubStatus.Faulted or WorkflowSubStatus.Cancelled))
        {
            return;
        }

        string? reason = instance.SubStatus == WorkflowSubStatus.Faulted
            ? instance.WorkflowState.Incidents.LastOrDefault()?.Message
            : null;

        await NotifyBridgeAsync(
            instance.Id,
            isFaulted: instance.SubStatus == WorkflowSubStatus.Faulted,
            isCancelled: instance.SubStatus == WorkflowSubStatus.Cancelled,
            reason,
            cancellationToken).ConfigureAwait(false);
    }

    public async Task HandleAsync(WorkflowFinished notification, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(notification);

        WorkflowState state = notification.WorkflowState;
        if (state.SubStatus is not (WorkflowSubStatus.Faulted or WorkflowSubStatus.Cancelled))
        {
            return;
        }

        string? reason = state.SubStatus == WorkflowSubStatus.Faulted
            ? state.Incidents.LastOrDefault()?.Message
            : null;

        await NotifyBridgeAsync(
            state.Id,
            isFaulted: state.SubStatus == WorkflowSubStatus.Faulted,
            isCancelled: state.SubStatus == WorkflowSubStatus.Cancelled,
            reason,
            cancellationToken).ConfigureAwait(false);
    }

    private async Task NotifyBridgeAsync(
        string workflowInstanceId,
        bool isFaulted,
        bool isCancelled,
        string? reason,
        CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(workflowInstanceId))
        {
            return;
        }

        await using AsyncServiceScope scope = scopeFactory.CreateAsyncScope();
        IApprovalRuntimeBridge? bridge = scope.ServiceProvider.GetService<IApprovalRuntimeBridge>();
        if (bridge is null)
        {
            return;
        }

        await bridge
            .HandleEngineTerminationSafetyNetAsync(
                workflowInstanceId,
                isFaulted,
                isCancelled,
                reason,
                cancellationToken)
            .ConfigureAwait(false);
    }
}

using FSH.Framework.Eventing.Abstractions;
using Microsoft.EntityFrameworkCore;
using Villsource.BuzMag.Leave.Contracts.Constants;
using Villsource.BuzMag.Leave.Contracts.Events;
using Villsource.BuzMag.Leave.Data;
using Villsource.BuzMag.Leave.Domain.Requests;
using Villsource.BuzMag.Leave.Domain.ValueObjects;

namespace Villsource.BuzMag.Leave.Events;

public interface ILeaveIntegrationEventPublisher
{
    Task PublishApprovedAsync(
        LeaveRequest request,
        string? tenantId,
        WorkflowInstanceKey workflowInstanceId,
        CancellationToken cancellationToken = default);

    Task PublishCancelledAsync(
        LeaveRequest request,
        string? tenantId,
        WorkflowInstanceKey? activeWorkflowInstanceId,
        string? reason,
        CancellationToken cancellationToken = default);
}

public sealed class LeaveIntegrationEventPublisher(
    LeaveDbContext dbContext,
    IEventBus? eventBus = null) : ILeaveIntegrationEventPublisher
{
    public async Task PublishApprovedAsync(
        LeaveRequest request,
        string? tenantId,
        WorkflowInstanceKey workflowInstanceId,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(request);
        if (eventBus is null)
        {
            return;
        }

        var leaveTypeInfo = await dbContext.LeaveTypes
            .AsNoTracking()
            .Where(x => x.Id == request.LeaveTypeId)
            .Select(x => new { x.ReferenceId, x.Code })
            .FirstOrDefaultAsync(cancellationToken)
            .ConfigureAwait(false);

        var approvedEvent = new LeaveRequestApprovedIntegrationEvent(
            Guid.CreateVersion7(),
            DateTime.UtcNow,
            tenantId,
            workflowInstanceId.Value,
            LeaveModuleConstants.ModuleName,
            request.ReferenceId.Value,
            request.RequestNo.Value,
            request.EmployeeRefId.Value,
            leaveTypeInfo?.ReferenceId.Value ?? string.Empty,
            leaveTypeInfo?.Code.Value ?? string.Empty,
            request.StartDate,
            request.EndDate,
            request.TotalUnits.Value,
            request.UnitType.Key,
            workflowInstanceId.Value);

        await eventBus.PublishAsync(approvedEvent, cancellationToken).ConfigureAwait(false);
    }

    public async Task PublishCancelledAsync(
        LeaveRequest request,
        string? tenantId,
        WorkflowInstanceKey? activeWorkflowInstanceId,
        string? reason,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(request);
        if (eventBus is null)
        {
            return;
        }

        string? instanceId = activeWorkflowInstanceId?.Value;
        var cancelledEvent = new LeaveRequestCancelledIntegrationEvent(
            Guid.CreateVersion7(),
            DateTime.UtcNow,
            tenantId,
            instanceId ?? request.RequestNo.Value,
            LeaveModuleConstants.ModuleName,
            request.ReferenceId.Value,
            request.RequestNo.Value,
            request.EmployeeRefId.Value,
            instanceId,
            reason);

        await eventBus.PublishAsync(cancelledEvent, cancellationToken).ConfigureAwait(false);
    }
}

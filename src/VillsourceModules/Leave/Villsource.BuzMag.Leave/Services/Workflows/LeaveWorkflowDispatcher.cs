using System.Text.Json;
using FSH.Framework.Core.Domain;
using Villsource.BuzMag.Approval.Contracts.Services;
using Villsource.BuzMag.Leave.Contracts.Constants;
using Villsource.BuzMag.Leave.Contracts.v1.Requests;
using Villsource.BuzMag.Leave.Domain.LeaveTypes;
using Villsource.BuzMag.Leave.Domain.Requests;
using Villsource.BuzMag.Leave.Domain.ValueObjects;
using Villsource.BuzMag.Leave.Domain.Workflows;

namespace Villsource.BuzMag.Leave.Services.Workflows;

public sealed record LeaveWorkflowDispatchContext(
    LeaveRequest Request,
    LeaveType LeaveType,
    WorkflowDefinitionKey WorkflowDefinitionId,
    string TenantId,
    int AttemptNumber,
    LeaveEmployeeWorkflowContext EmployeeContext,
    LeaveCalculationResultDto Calculation,
    string? ActorId,
    DateTimeOffset SubmittedAt);

public sealed record LeaveWorkflowDispatchOutcome(
    bool Succeeded,
    LeaveWorkflowExecution Execution,
    WorkflowInstanceKey? WorkflowInstanceId,
    string CorrelationId,
    string? ErrorMessage);

public interface ILeaveWorkflowDispatcher
{
    Task<LeaveWorkflowDispatchOutcome> DispatchAsync(
        LeaveWorkflowDispatchContext context,
        CancellationToken cancellationToken = default);

    Task TryCancelOrphanedApprovalAsync(
        string documentKey,
        string? actorId,
        string reason);
}

public sealed class LeaveWorkflowDispatcher(
    IApprovalService approvalService,
    ILeaveActorResolver actorResolver) : ILeaveWorkflowDispatcher
{
    public async Task<LeaveWorkflowDispatchOutcome> DispatchAsync(
        LeaveWorkflowDispatchContext context,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(context);

        string correlationId = LeaveWorkflowPayloadFactory.BuildCorrelationId(context.Request.DocumentKey);
        LeaveWorkflowInputPayload payload = LeaveWorkflowPayloadFactory.BuildInputPayload(
            context.Request,
            context.LeaveType,
            context.TenantId,
            context.AttemptNumber,
            correlationId,
            context.EmployeeContext,
            context.Calculation);

        string payloadJson = JsonSerializer.Serialize(payload, LeaveWorkflowPayloadFactory.SerializerOptions);
        LeaveWorkflowExecution execution = LeaveWorkflowExecution.Create(
            context.Request.Id,
            context.AttemptNumber,
            context.WorkflowDefinitionId,
            correlationId,
            payloadJson,
            context.ActorId,
            context.SubmittedAt);

        try
        {
            string? initiator = await actorResolver.ResolveInitiatorPersonRefIdAsync(
                context.ActorId,
                ((IAuditableEntity)context.Request).CreatedBy,
                cancellationToken).ConfigureAwait(false);

            using JsonDocument payloadDoc = JsonSerializer.SerializeToDocument(
                payload,
                LeaveWorkflowPayloadFactory.SerializerOptions);

            SubmitApprovalRequest approvalRequest = LeaveWorkflowPayloadFactory.BuildSubmitApprovalRequest(
                context.WorkflowDefinitionId,
                context.Request,
                context.LeaveType,
                context.EmployeeContext,
                initiator,
                context.ActorId,
                payloadDoc);

            SubmitApprovalResult result = await approvalService
                .SubmitAsync(approvalRequest, cancellationToken)
                .ConfigureAwait(false);

            return MapApprovalResult(result, execution, correlationId);
        }
#pragma warning disable CA1031 // Compensating rollback must catch external workflow dispatch failures so pending balance is never orphaned.
        catch (Exception ex)
        {
            return new LeaveWorkflowDispatchOutcome(false, execution, null, correlationId, ex.Message);
        }
#pragma warning restore CA1031
    }

    public async Task TryCancelOrphanedApprovalAsync(string documentKey, string? actorId, string reason)
    {
        try
        {
            await approvalService
                .CancelBySourceAsync(
                    LeaveModuleConstants.ModuleName,
                    LeaveModuleConstants.LeaveRequestDocumentTypeCode,
                    documentKey,
                    actorId,
                    reason,
                    CancellationToken.None)
                .ConfigureAwait(false);
        }
#pragma warning disable CA1031 // Best-effort cleanup of orphaned approval document on persistence failure must not mask the original error.
        catch
        {
            // Ignore secondary cancellation errors so the original persistence exception propagates.
        }
#pragma warning restore CA1031
    }

    private static LeaveWorkflowDispatchOutcome MapApprovalResult(
        SubmitApprovalResult result,
        LeaveWorkflowExecution execution,
        string correlationId)
    {
        if (!result.Succeeded || string.IsNullOrWhiteSpace(result.WorkflowInstanceId))
        {
            string error = string.IsNullOrWhiteSpace(result.ErrorMessage)
                ? "Approval submission returned an unsuccessful result without a workflow instance ID."
                : result.ErrorMessage;
            return new LeaveWorkflowDispatchOutcome(false, execution, null, correlationId, error);
        }

        WorkflowInstanceKey instanceKey = WorkflowInstanceKey.From(result.WorkflowInstanceId);
        execution.MarkDispatched(instanceKey, 1);

        return new LeaveWorkflowDispatchOutcome(
            true,
            execution,
            instanceKey,
            result.CorrelationId ?? correlationId,
            null);
    }
}

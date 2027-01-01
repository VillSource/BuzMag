using System.Text.Json;
using FSH.Framework.Core.Domain;
using Villsource.BuzMag.Approval.Contracts.Services;
using Villsource.BuzMag.Leave.Contracts.Constants;
using Villsource.BuzMag.Leave.Contracts.v1.Requests;
using Villsource.BuzMag.Leave.Domain.LeaveTypes;
using Villsource.BuzMag.Leave.Domain.Requests;
using Villsource.BuzMag.Leave.Domain.ValueObjects;

namespace Villsource.BuzMag.Leave.Services.Workflows;

internal static class LeaveWorkflowPayloadFactory
{
    internal static readonly JsonSerializerOptions SerializerOptions = new(JsonSerializerDefaults.Web);

    public static string BuildCorrelationId(string documentKey)
    {
#pragma warning disable CA1308 // Correlation ID prefix intentionally uses lowercase source:objectType format.
        return $"{LeaveModuleConstants.ModuleName.ToLowerInvariant()}:{LeaveModuleConstants.LeaveRequestDocumentTypeCode.ToLowerInvariant()}:{documentKey}";
#pragma warning restore CA1308
    }

    public static LeaveWorkflowInputPayload BuildInputPayload(
        LeaveRequest request,
        LeaveType leaveType,
        string tenantId,
        int attemptNumber,
        string correlationId,
        LeaveEmployeeWorkflowContext employeeContext,
        LeaveCalculationResultDto calculation)
    {
        var employeePayload = new LeaveWorkflowEmployeePayload(
            employeeContext.EmployeeRefId.Value,
            employeeContext.EmployeeCode,
            employeeContext.FullName,
            employeeContext.BranchRefId?.Value,
            employeeContext.DepartmentRefId,
            employeeContext.ManagerRefId);

        var leavePayload = new LeaveWorkflowLeavePayload(
            leaveType.ReferenceId.Value,
            leaveType.Code.Value,
            leaveType.Name,
            leaveType.IsPaid,
            request.StartDate,
            request.EndDate,
            calculation.TotalUnits,
            calculation.UnitType,
            request.Reason,
            request.AttachmentRefs.Count > 0,
            request.AttachmentRefs.Count);

        var daysPayload = calculation.Days
            .Select(d => new LeaveWorkflowDayPayload(
                d.Date,
                d.Portion,
                d.DeductedUnits,
                d.ResolvedDayType,
                d.WasCounted))
            .ToList();

        return new LeaveWorkflowInputPayload(
            request.ReferenceId.Value,
            request.RequestNo.Value,
            tenantId,
            attemptNumber,
            correlationId,
            employeePayload,
            leavePayload,
            daysPayload);
    }

    public static SubmitApprovalRequest BuildSubmitApprovalRequest(
        WorkflowDefinitionKey workflowDefinitionId,
        LeaveRequest request,
        LeaveType leaveType,
        LeaveEmployeeWorkflowContext employeeContext,
        string? initiatorPersonRefId,
        string? actorId,
        JsonDocument payloadDoc)
    {
        string documentKey = request.DocumentKey;
        return new SubmitApprovalRequest(
            WorkflowDefinitionId: workflowDefinitionId.Value,
            SourceRef: new ApprovalSourceRef(
                Source: LeaveModuleConstants.ModuleName,
                DocumentType: LeaveModuleConstants.LeaveRequestDocumentTypeCode,
                DocumentNo: documentKey,
                SourceDocumentRefId: request.ReferenceId.Value,
                SourceUrl: $"/leave/requests/{request.ReferenceId.Value}"),
            Actors: new ApprovalActors(
                AnchorPersonRefId: employeeContext.AnchorRefId,
                InitiatorPersonRefId: initiatorPersonRefId,
                InitiatorUserId: actorId ?? ((IAuditableEntity)request).CreatedBy),
            Payload: payloadDoc,
            Title: $"{leaveType.Name} · {documentKey}");
    }
}

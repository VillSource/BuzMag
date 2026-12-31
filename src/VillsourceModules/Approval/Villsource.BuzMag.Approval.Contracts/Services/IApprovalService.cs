using System.Text.Json;
using Villsource.BuzMag.Approval.Contracts.Dtos;

namespace Villsource.BuzMag.Approval.Contracts.Services;

public sealed record ApprovalSourceRef(
    string Source,
    string DocumentType,
    string DocumentNo,
    string? SourceDocumentRefId = null,
    string? SourceUrl = null);

public sealed record ApprovalActors(
    string AnchorPersonRefId,
    string? AnchorUserId = null,
    string? InitiatorPersonRefId = null,
    string? InitiatorUserId = null);

public sealed record SubmitApprovalRequest(
    string WorkflowDefinitionId,
    ApprovalSourceRef SourceRef,
    ApprovalActors Actors,
    JsonDocument Payload,
    string? Title = null);

public sealed record SubmitApprovalResult(
    bool Succeeded,
    string? DocumentRefId,
    int? AttemptNo,
    string? WorkflowInstanceId,
    string? CorrelationId,
    string? ErrorCode = null,
    string? ErrorMessage = null)
{
    public static SubmitApprovalResult Success(
        string documentRefId,
        int attemptNo,
        string workflowInstanceId,
        string correlationId) =>
        new(true, documentRefId, attemptNo, workflowInstanceId, correlationId);

    public static SubmitApprovalResult Failure(string errorCode, string errorMessage) =>
        new(false, null, null, null, null, errorCode, errorMessage);
}

public interface IApprovalService
{
    Task<SubmitApprovalResult> SubmitAsync(
        SubmitApprovalRequest request,
        CancellationToken cancellationToken = default);

    Task<bool> CancelBySourceAsync(
        string source,
        string documentType,
        string documentNo,
        string? actorUserId = null,
        string? reason = null,
        CancellationToken cancellationToken = default);

    Task<ApprovalDocumentDetailDto?> GetBySourceAsync(
        string source,
        string documentType,
        string documentNo,
        CancellationToken cancellationToken = default);
}

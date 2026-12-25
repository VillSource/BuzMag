using Mediator;

namespace Villsource.BuzMag.Leave.Contracts.v1.Requests;

public sealed record LeaveCalculationDayDto(
    DateOnly Date,
    string Portion,
    decimal DeductedUnits,
    string ResolvedDayType,
    string? ShiftDefinitionRefId,
    bool WasCounted);

public sealed record LeaveCalculationResultDto(
    string EmployeeRefId,
    string LeaveTypeRefId,
    int PolicyYear,
    DateOnly StartDate,
    DateOnly EndDate,
    string Portion,
    string UnitType,
    decimal TotalUnits,
    decimal AvailableBalance,
    bool HasSufficientBalance,
    bool HasOverlap,
    IReadOnlyList<LeaveCalculationDayDto> Days,
    IReadOnlyList<string> ValidationErrors);

public sealed record LeaveWorkflowEmployeePayload(
    string EmployeeRefId,
    string EmployeeCode,
    string FullName,
    string? BranchRefId,
    string? DepartmentRefId,
    string? ManagerRefId);

public sealed record LeaveWorkflowLeavePayload(
    string LeaveTypeRefId,
    string LeaveTypeCode,
    string LeaveTypeName,
    bool IsPaid,
    DateOnly StartDate,
    DateOnly EndDate,
    decimal TotalUnits,
    string UnitType,
    string? Reason,
    bool HasAttachments,
    int AttachmentCount);

public sealed record LeaveWorkflowDayPayload(
    DateOnly Date,
    string Portion,
    decimal DeductedUnits,
    string ResolvedDayType,
    bool WasCounted);

public sealed record LeaveWorkflowInputPayload(
    string LeaveRequestRefId,
    string RequestNo,
    string TenantId,
    int AttemptNumber,
    string CorrelationId,
    LeaveWorkflowEmployeePayload Employee,
    LeaveWorkflowLeavePayload Leave,
    IReadOnlyList<LeaveWorkflowDayPayload> Days);

public sealed record PreviewLeaveRequestQuery(
    string EmployeeRefId,
    string LeaveTypeRefId,
    DateOnly StartDate,
    DateOnly EndDate,
    string Portion = "FULL_DAY",
    decimal? RequestedHoursPerDay = null,
    string? ExcludeLeaveRequestRefId = null) : IQuery<LeaveCalculationResultDto>;

public sealed record LeaveSubmissionResultDto(
    string LeaveRequestRefId,
    string RequestNo,
    int AttemptNumber,
    string WorkflowDefinitionId,
    int? WorkflowVersion,
    string WorkflowInstanceId,
    string CorrelationId,
    decimal TotalUnits,
    decimal RemainingAvailable);

public sealed record SubmitLeaveRequestCommand(
    string LeaveRequestRefId,
    string? ActorId = null) : ICommand<LeaveSubmissionResultDto>;

public sealed record ApproveLeaveRequestCommand(
    string LeaveRequestRefId,
    string WorkflowInstanceId,
    string? ActorId = null,
    string? Remark = null) : ICommand<LeaveOutcomeResultDto>;

public sealed record RejectLeaveRequestCommand(
    string LeaveRequestRefId,
    string WorkflowInstanceId,
    string? ActorId = null,
    string? Reason = null) : ICommand<LeaveOutcomeResultDto>;

public sealed record ReturnLeaveRequestCommand(
    string LeaveRequestRefId,
    string WorkflowInstanceId,
    string? ActorId = null,
    string? Reason = null) : ICommand<LeaveOutcomeResultDto>;

public sealed record CancelLeaveRequestCommand(
    string LeaveRequestRefId,
    string? ActorId = null,
    string? Reason = null) : ICommand<LeaveOutcomeResultDto>;

public sealed record LeaveOutcomeResultDto(
    string LeaveRequestRefId,
    string Status,
    bool Applied,
    string? Message = null);

using FSH.Framework.Shared.Persistence;
using Mediator;

namespace Villsource.BuzMag.Leave.Contracts.v1.Requests;

public sealed record LeaveRequestDayDto(
    DateOnly LeaveDate,
    string Portion,
    decimal DeductedUnits,
    string ResolvedDayType,
    string? ShiftDefinitionRefId,
    bool WasCounted);

public sealed record LeaveRequestDto(
    string RefId,
    string RequestNo,
    string EmployeeRefId,
    string LeaveTypeRefId,
    int PolicyYear,
    DateOnly StartDate,
    DateOnly EndDate,
    string Portion,
    decimal? RequestedHoursPerDay,
    decimal TotalUnits,
    string UnitType,
    string? Reason,
    IReadOnlyList<string> AttachmentRefs,
    string Status,
    DateTimeOffset? SubmittedAt,
    string? CurrentWorkflowInstanceId,
    string? ExternalWorkflowStatus,
    IReadOnlyList<LeaveRequestDayDto> Days);

public sealed record CreateLeaveRequestDraftCommand(
    string EmployeeRefId,
    string LeaveTypeRefId,
    DateOnly StartDate,
    DateOnly EndDate,
    string Portion = "FULL_DAY",
    decimal? RequestedHoursPerDay = null,
    string? Reason = null,
    IReadOnlyList<string>? AttachmentRefs = null) : ICommand<string>;

public sealed record UpdateLeaveRequestDraftRequest(
    string LeaveTypeRefId,
    DateOnly StartDate,
    DateOnly EndDate,
    string Portion,
    decimal? RequestedHoursPerDay,
    string? Reason,
    IReadOnlyList<string>? AttachmentRefs);

public sealed record UpdateLeaveRequestDraftCommand(
    string RefId,
    string LeaveTypeRefId,
    DateOnly StartDate,
    DateOnly EndDate,
    string Portion,
    decimal? RequestedHoursPerDay,
    string? Reason,
    IReadOnlyList<string>? AttachmentRefs) : ICommand;

public sealed record GetLeaveRequestByRefIdQuery(string RefId) : IQuery<LeaveRequestDto>;

public sealed record SearchLeaveRequestsQuery(
    string? EmployeeRefId = null,
    string? LeaveTypeRefId = null,
    string? Status = null,
    int? PolicyYear = null,
    DateOnly? FromDate = null,
    DateOnly? ToDate = null,
    int PageNumber = 1,
    int PageSize = 20) : IQuery<PagedResponse<LeaveRequestDto>>;

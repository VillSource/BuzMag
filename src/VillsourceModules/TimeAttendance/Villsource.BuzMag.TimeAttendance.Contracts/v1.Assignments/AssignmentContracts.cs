using Mediator;

namespace Villsource.BuzMag.TimeAttendance.Contracts.v1.Assignments;

public sealed record EmployeeScheduleAssignmentDto(
    string RefId,
    string EmployeeRefId,
    string WorkScheduleTemplateRefId,
    string? WorkScheduleTemplateCode,
    string? WorkScheduleTemplateName,
    string? HolidayCalendarOverrideRefId,
    DateOnly? CycleAnchorDate,
    DateOnly EffectiveFrom,
    DateOnly? EffectiveTo);

public sealed record AssignEmployeeScheduleCommand(
    string EmployeeRefId,
    string WorkScheduleTemplateRefId,
    DateOnly EffectiveFrom,
    DateOnly? EffectiveTo = null,
    DateOnly? CycleAnchorDate = null,
    string? HolidayCalendarOverrideRefId = null) : ICommand<string>;

public sealed record UpdateEmployeeScheduleAssignmentCommand(
    string RefId,
    string WorkScheduleTemplateRefId,
    DateOnly EffectiveFrom,
    DateOnly? EffectiveTo = null,
    DateOnly? CycleAnchorDate = null,
    string? HolidayCalendarOverrideRefId = null) : ICommand<Unit>;

public sealed record UpdateEmployeeScheduleAssignmentRequest(
    string WorkScheduleTemplateRefId,
    DateOnly EffectiveFrom,
    DateOnly? EffectiveTo = null,
    DateOnly? CycleAnchorDate = null,
    string? HolidayCalendarOverrideRefId = null);

public sealed record DeleteEmployeeScheduleAssignmentCommand(string RefId) : ICommand<Unit>;

public sealed record GetEmployeeScheduleAssignmentsQuery(
    string EmployeeRefId,
    DateOnly? FromDate = null,
    DateOnly? ToDate = null) : IQuery<IReadOnlyList<EmployeeScheduleAssignmentDto>>;

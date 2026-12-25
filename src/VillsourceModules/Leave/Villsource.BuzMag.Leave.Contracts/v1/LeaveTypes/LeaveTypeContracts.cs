using FSH.Framework.Shared.Persistence;
using Mediator;

namespace Villsource.BuzMag.Leave.Contracts.v1.LeaveTypes;

public sealed record LeaveTypeDto(
    string RefId,
    string Code,
    string Name,
    string? InternationalName,
    bool IsPaid,
    bool AllowFullDay,
    bool AllowHalfDay,
    bool AllowHour,
    bool CountWeeklyOffAsLeave,
    bool CountPublicHolidayAsLeave,
    bool RequiresAttachment,
    bool AllowNegativeBalance,
    bool IsCompOff,
    bool IsActive);

public sealed record CreateLeaveTypeCommand(
    string Code,
    string Name,
    string? InternationalName = null,
    bool IsPaid = true,
    bool AllowFullDay = true,
    bool AllowHalfDay = false,
    bool AllowHour = false,
    bool CountWeeklyOffAsLeave = false,
    bool CountPublicHolidayAsLeave = false,
    bool RequiresAttachment = false,
    bool AllowNegativeBalance = false,
    bool IsCompOff = false) : ICommand<string>;

public sealed record UpdateLeaveTypeRequest(
    string Name,
    string? InternationalName,
    bool IsPaid,
    bool AllowFullDay,
    bool AllowHalfDay,
    bool AllowHour,
    bool CountWeeklyOffAsLeave,
    bool CountPublicHolidayAsLeave,
    bool RequiresAttachment,
    bool AllowNegativeBalance,
    bool IsCompOff);

public sealed record UpdateLeaveTypeCommand(
    string RefId,
    string Name,
    string? InternationalName,
    bool IsPaid,
    bool AllowFullDay,
    bool AllowHalfDay,
    bool AllowHour,
    bool CountWeeklyOffAsLeave,
    bool CountPublicHolidayAsLeave,
    bool RequiresAttachment,
    bool AllowNegativeBalance,
    bool IsCompOff) : ICommand;

public sealed record ActivateLeaveTypeCommand(string RefId) : ICommand;

public sealed record DeactivateLeaveTypeCommand(string RefId) : ICommand;

public sealed record DeleteLeaveTypeCommand(string RefId) : ICommand;

public sealed record GetLeaveTypeByRefIdQuery(string RefId) : IQuery<LeaveTypeDto>;

public sealed record SearchLeaveTypesQuery(
    string? Keyword = null,
    bool? IsActive = null,
    int PageNumber = 1,
    int PageSize = 20) : IQuery<PagedResponse<LeaveTypeDto>>;

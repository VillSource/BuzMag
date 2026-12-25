using FSH.Framework.Shared.Persistence;
using Mediator;

namespace Villsource.BuzMag.TimeAttendance.Contracts.v1.Shifts;

public sealed record ShiftDefinitionDto(
    string RefId,
    string Code,
    string Name,
    TimeOnly StartTime,
    TimeOnly EndTime,
    int BreakMinutes,
    int ExpectedWorkMinutes,
    bool CrossesMidnight,
    TimeOnly? FirstHalfEndTime,
    TimeOnly? SecondHalfStartTime,
    string? ColorHex,
    bool IsActive);

public sealed record CreateShiftDefinitionCommand(
    string Code,
    string Name,
    TimeOnly StartTime,
    TimeOnly EndTime,
    int BreakMinutes,
    int ExpectedWorkMinutes,
    bool CrossesMidnight,
    TimeOnly? FirstHalfEndTime = null,
    TimeOnly? SecondHalfStartTime = null,
    string? ColorHex = null) : ICommand<string>;

public sealed record UpdateShiftDefinitionCommand(
    string RefId,
    string Name,
    TimeOnly StartTime,
    TimeOnly EndTime,
    int BreakMinutes,
    int ExpectedWorkMinutes,
    bool CrossesMidnight,
    TimeOnly? FirstHalfEndTime = null,
    TimeOnly? SecondHalfStartTime = null,
    string? ColorHex = null) : ICommand<Unit>;

public sealed record UpdateShiftDefinitionRequest(
    string Name,
    TimeOnly StartTime,
    TimeOnly EndTime,
    int BreakMinutes,
    int ExpectedWorkMinutes,
    bool CrossesMidnight,
    TimeOnly? FirstHalfEndTime = null,
    TimeOnly? SecondHalfStartTime = null,
    string? ColorHex = null);

public sealed record ActivateShiftDefinitionCommand(string RefId) : ICommand<Unit>;
public sealed record DeactivateShiftDefinitionCommand(string RefId) : ICommand<Unit>;
public sealed record DeleteShiftDefinitionCommand(string RefId) : ICommand<Unit>;

public sealed record GetShiftDefinitionByRefIdQuery(string RefId) : IQuery<ShiftDefinitionDto>;

public sealed record SearchShiftDefinitionsQuery : IPagedQuery, IQuery<PagedResponse<ShiftDefinitionDto>>
{
    public int? PageNumber { get; set; }
    public int? PageSize { get; set; }
    public string? Sort { get; set; }
    public string? Keyword { get; set; }
    public bool? IsActive { get; set; }
}

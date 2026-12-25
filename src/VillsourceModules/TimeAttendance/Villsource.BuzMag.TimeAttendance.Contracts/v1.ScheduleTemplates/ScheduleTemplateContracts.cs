using FSH.Framework.Shared.Persistence;
using Mediator;

namespace Villsource.BuzMag.TimeAttendance.Contracts.v1.ScheduleTemplates;

public sealed record WorkSchedulePatternDayDto(
    string RefId,
    int DayIndex,
    bool IsWeeklyOff,
    string? ShiftDefinitionRefId);

public sealed record WorkScheduleTemplateDto(
    string RefId,
    string Code,
    string Name,
    string ScheduleMode,
    string HolidayBehavior,
    int? CycleLengthDays,
    bool IsActive,
    IReadOnlyList<WorkSchedulePatternDayDto> PatternDays);

public sealed record WorkScheduleTemplateSummaryDto(
    string RefId,
    string Code,
    string Name,
    string ScheduleMode,
    string HolidayBehavior,
    int? CycleLengthDays,
    bool IsActive);

public sealed record PatternDayInput(
    int DayIndex,
    bool IsWeeklyOff,
    string? ShiftDefinitionRefId);

public sealed record CreateWorkScheduleTemplateCommand(
    string Code,
    string Name,
    string ScheduleMode,
    string HolidayBehavior,
    int? CycleLengthDays = null,
    IReadOnlyList<PatternDayInput>? PatternDays = null) : ICommand<string>;

public sealed record UpdateWorkScheduleTemplateCommand(
    string RefId,
    string Name,
    string ScheduleMode,
    string HolidayBehavior,
    int? CycleLengthDays = null) : ICommand<Unit>;

public sealed record UpdateWorkScheduleTemplateRequest(
    string Name,
    string ScheduleMode,
    string HolidayBehavior,
    int? CycleLengthDays = null);

public sealed record ReplaceSchedulePatternDaysCommand(
    string WorkScheduleTemplateRefId,
    IReadOnlyList<PatternDayInput> PatternDays) : ICommand<Unit>;

public sealed record ReplaceSchedulePatternDaysRequest(
    IReadOnlyList<PatternDayInput> PatternDays);

public sealed record ActivateWorkScheduleTemplateCommand(string RefId) : ICommand<Unit>;
public sealed record DeactivateWorkScheduleTemplateCommand(string RefId) : ICommand<Unit>;
public sealed record DeleteWorkScheduleTemplateCommand(string RefId) : ICommand<Unit>;

public sealed record GetWorkScheduleTemplateByRefIdQuery(string RefId) : IQuery<WorkScheduleTemplateDto>;

public sealed record SearchWorkScheduleTemplatesQuery : IPagedQuery, IQuery<PagedResponse<WorkScheduleTemplateSummaryDto>>
{
    public int? PageNumber { get; set; }
    public int? PageSize { get; set; }
    public string? Sort { get; set; }
    public string? Keyword { get; set; }
    public string? ScheduleMode { get; set; }
    public bool? IsActive { get; set; }
}

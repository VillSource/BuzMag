using Mediator;

namespace Villsource.BuzMag.TimeAttendance.Contracts.v1.Roster;

public sealed record ShiftRosterEntryDto(
    string RefId,
    string EmployeeRefId,
    DateOnly WorkDate,
    string EntryType,
    string? ShiftDefinitionRefId,
    string Status,
    string? Note);

public sealed record UpsertShiftRosterEntryCommand(
    string EmployeeRefId,
    DateOnly WorkDate,
    string EntryType,
    string? ShiftDefinitionRefId = null,
    string? Note = null) : ICommand<string>;

public sealed record PublishShiftRosterEntryCommand(string RefId) : ICommand<Unit>;

public sealed record BulkPublishRosterEntriesCommand(
    string? EmployeeRefId,
    DateOnly FromDate,
    DateOnly ToDate,
    IReadOnlyList<string>? EntryRefIds = null) : ICommand<int>;

public sealed record DeleteShiftRosterEntryCommand(string RefId) : ICommand<Unit>;

public sealed record GetEmployeeRosterRangeQuery(
    string EmployeeRefId,
    DateOnly FromDate,
    DateOnly ToDate,
    bool? PublishedOnly = null) : IQuery<IReadOnlyList<ShiftRosterEntryDto>>;

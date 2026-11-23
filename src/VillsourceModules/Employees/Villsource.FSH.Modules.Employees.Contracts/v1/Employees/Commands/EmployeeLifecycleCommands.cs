using Mediator;

namespace Villsource.FSH.Modules.Employees.Contracts.v1.Employees.Commands;

public sealed record UpdateEmployeeStatusCommand(string RefId, string Status) : ICommand<string>;

public sealed record BindEmployeeUserCommand(string RefId, string UserId) : ICommand<string>;

public sealed record UnbindEmployeeUserCommand(string RefId) : ICommand<string>;

public sealed record ActivateEmployeeCommand(string RefId) : ICommand<string>;

public sealed record DeactivateEmployeeCommand(string RefId) : ICommand<string>;

public sealed record TerminateEmployeeCommand(
    string RefId,
    DateTimeOffset TerminationDate,
    string? Reason = null) : ICommand<string>;

public sealed record DeleteEmployeeCommand(string RefId) : ICommand<string>;

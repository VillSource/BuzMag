using Elsa.Extensions;
using Elsa.Workflows;
using Elsa.Workflows.Attributes;
using Elsa.Workflows.Models;
using Villsource.FSH.Modules.Employees.Contracts.Services.Dtos;
using Villsource.FSH.Modules.Organization.Contracts.Services.Dtos;
using Villsource.Modules.Elsa.Core.Activities.Base;

namespace Villsource.FSH.Modules.Employees.Workflows.Activities.Base;

public abstract class EmployeeResolutionActivityBase : ObjectActivityBase<EmployeeDirectoryItemDto>
{
    [Output(Description = "Identity UserId of the resolved employee (string?), or null if unbound/not found.")]
    public Output<string?> UserId { get; set; } = default!;

    [Output(Description = "Primary Position RefId of the resolved employee (string?), or null.")]
    public Output<string?> PrimaryPositionRefId { get; set; } = default!;

    protected void SetOutputs(ActivityExecutionContext context, EmployeeDirectoryItemDto? employee)
    {
        SetObjectResult(context, employee);
        UserId.Set(context, employee?.UserId);
        PrimaryPositionRefId.Set(context, employee?.PrimaryPositionRefId);
    }
}

public abstract class EmployeeListResolutionActivityBase : ListActivityBase<EmployeeDirectoryItemDto>
{
    [Output(Description = "First employee in the list (EmployeeDirectoryItemDto?), or null when empty.")]
    public Output<EmployeeDirectoryItemDto?> FirstEmployee { get; set; } = default!;

    [Output(Description = "Non-null Identity UserIds for all resolved employees.")]
    public Output<IReadOnlyList<string>> UserIds { get; set; } = default!;

    protected void SetOutputs(ActivityExecutionContext context, IReadOnlyList<EmployeeDirectoryItemDto> employees)
    {
        ArgumentNullException.ThrowIfNull(employees);

        SetListResult(context, employees);
        FirstEmployee.Set(context, employees.Count > 0 ? employees[0] : null);
        UserIds.Set(context, employees
            .Where(e => !string.IsNullOrWhiteSpace(e.UserId))
            .Select(e => e.UserId!)
            .Distinct(StringComparer.Ordinal)
            .ToList());
    }
}

public abstract class EmployeeManagerResolutionActivityBase : ObjectActivityBase<EmployeeManagerResolutionDto>
{
    [Output(Description = "Effective manager position (ChainOfCommandPositionDto?), or null.")]
    public Output<ChainOfCommandPositionDto?> EffectiveManagerPosition { get; set; } = default!;

    [Output(Description = "First active employee occupying the effective manager position (EmployeeDirectoryItemDto?), or null.")]
    public Output<EmployeeDirectoryItemDto?> FirstManagerEmployee { get; set; } = default!;

    [Output(Description = "Identity UserId of the first effective manager employee (string?), or null.")]
    public Output<string?> FirstManagerUserId { get; set; } = default!;

    [Output(Description = "All non-null Identity UserIds of employees occupying the effective manager position.")]
    public Output<IReadOnlyList<string>> ManagerUserIds { get; set; } = default!;

    [Output(Description = "True when an active delegation substituted the nominal manager.")]
    public Output<bool> IsDelegated { get; set; } = default!;

    protected void SetOutputs(ActivityExecutionContext context, EmployeeManagerResolutionDto? resolution)
    {
        SetObjectResult(context, resolution);
        EffectiveManagerPosition.Set(context, resolution?.EffectiveManagerPosition);
        var employees = resolution?.EffectiveManagerEmployees ?? [];
        var first = employees.Count > 0 ? employees[0] : null;
        FirstManagerEmployee.Set(context, first);
        FirstManagerUserId.Set(context, first?.UserId);
        ManagerUserIds.Set(context, employees
            .Where(e => !string.IsNullOrWhiteSpace(e.UserId))
            .Select(e => e.UserId!)
            .Distinct(StringComparer.Ordinal)
            .ToList());
        IsDelegated.Set(context, resolution?.IsDelegated ?? false);
    }
}

using Elsa.Extensions;
using Elsa.Workflows;
using Elsa.Workflows.Attributes;
using Elsa.Workflows.Models;
using Elsa.Workflows.UIHints;
using Villsource.FSH.Modules.Employees.Contracts.Services;
using Villsource.FSH.Modules.Employees.Workflows.Activities.Base;
using Villsource.FSH.Modules.Employees.Workflows.Constants;
using Villsource.Modules.Elsa.Core.Helpers;

namespace Villsource.FSH.Modules.Employees.Workflows.Activities;

[Activity(
    Category = EmployeesActivityConstants.Category,
    Version = 1,
    DisplayName = "Get Employee By User ID",
    Description = "Resolves an employee directory profile and primary position from an Identity User ID."
)]
public class GetEmployeeByUserId : EmployeeResolutionActivityBase
{
    [Input(
        DisplayName = "User ID",
        Description = "The Identity User ID linked to the employee.",
        UIHint = InputUIHints.SingleLine
    )]
    public Input<string> TargetUserId { get; set; } = default!;

    protected override async ValueTask ExecuteAsync(ActivityExecutionContext context)
    {
        ArgumentNullException.ThrowIfNull(context);

        var service = context.GetRequiredService<IEmployeeDirectoryService>();
        var userId = WorkflowJsonHelper.RequireNonEmpty(TargetUserId.GetOrDefault(context), nameof(TargetUserId));

        var result = await service.GetByUserIdAsync(userId, context.CancellationToken).ConfigureAwait(false);
        SetOutputs(context, result);
    }
}

[Activity(
    Category = EmployeesActivityConstants.Category,
    Version = 1,
    DisplayName = "Get Employee By Ref ID",
    Description = "Resolves an employee directory profile and primary position from an Employee Reference ID."
)]
public class GetEmployeeByRefId : EmployeeResolutionActivityBase
{
    [Input(
        DisplayName = "Employee Ref ID",
        Description = "The ReferenceId of the employee.",
        UIHint = InputUIHints.SingleLine
    )]
    public Input<string> EmployeeRefId { get; set; } = default!;

    protected override async ValueTask ExecuteAsync(ActivityExecutionContext context)
    {
        ArgumentNullException.ThrowIfNull(context);

        var service = context.GetRequiredService<IEmployeeDirectoryService>();
        var empRef = WorkflowJsonHelper.RequireNonEmpty(EmployeeRefId.GetOrDefault(context), nameof(EmployeeRefId));

        var result = await service.GetByRefIdAsync(empRef, context.CancellationToken).ConfigureAwait(false);
        SetOutputs(context, result);
    }
}

[Activity(
    Category = EmployeesActivityConstants.Category,
    Version = 1,
    DisplayName = "Get Position Incumbents",
    Description = "Resolves active employees (and their User IDs) currently occupying a given Organization Position."
)]
public class GetPositionIncumbents : EmployeeListResolutionActivityBase
{
    [Input(
        DisplayName = "Position Ref ID",
        Description = "The ReferenceId of the Organization Position.",
        UIHint = InputUIHints.SingleLine
    )]
    public Input<string> PositionRefId { get; set; } = default!;

    [Input(
        DisplayName = "Include Acting",
        Description = "If true, includes employees in temporary Acting assignments on the position.",
        DefaultValue = false
    )]
    public Input<bool> IncludeActing { get; set; } = new(false);

    [Input(
        DisplayName = "As Of (UTC)",
        Description = "Optional UTC timestamp to evaluate assignment validity.",
        UIHint = InputUIHints.SingleLine
    )]
    public Input<DateTimeOffset?> AsOfUtc { get; set; } = default!;

    protected override async ValueTask ExecuteAsync(ActivityExecutionContext context)
    {
        ArgumentNullException.ThrowIfNull(context);

        var service = context.GetRequiredService<IEmployeeDirectoryService>();
        var posRef = WorkflowJsonHelper.RequireNonEmpty(PositionRefId.GetOrDefault(context), nameof(PositionRefId));
        var includeActing = IncludeActing.GetOrDefault(context);
        var asOfUtc = AsOfUtc.GetOrDefault(context);

        var incumbents = await service.GetPositionIncumbentsAsync(
            posRef,
            includeActing,
            asOfUtc,
            context.CancellationToken).ConfigureAwait(false);

        SetOutputs(context, incumbents.Select(i => i.Employee).ToList());
    }
}

using Elsa.Extensions;
using Elsa.Workflows;
using Elsa.Workflows.Attributes;
using Elsa.Workflows.Models;
using Elsa.Workflows.UIHints;
using Villsource.FSH.Modules.Employees.Contracts.Services;
using Villsource.FSH.Modules.Employees.Contracts.Services.Dtos;
using Villsource.FSH.Modules.Employees.Workflows.Activities.Base;
using Villsource.FSH.Modules.Employees.Workflows.Constants;
using Villsource.Modules.Elsa.Core.Activities.Base;
using Villsource.Modules.Elsa.Core.Helpers;

namespace Villsource.FSH.Modules.Employees.Workflows.Activities;

[Activity(
    Category = EmployeesActivityConstants.Category,
    Version = 1,
    DisplayName = "Resolve Employee Effective Manager",
    Description = "Resolves the effective manager position and concrete manager employees/UserIds for an employee."
)]
public class ResolveEmployeeEffectiveManager : EmployeeManagerResolutionActivityBase
{
    [Input(
        DisplayName = "Employee Ref ID",
        Description = "The ReferenceId of the requester employee (optional if User ID is supplied).",
        UIHint = InputUIHints.SingleLine
    )]
    public Input<string?> EmployeeRefId { get; set; } = default!;

    [Input(
        DisplayName = "User ID",
        Description = "The Identity User ID of the requester employee (used when Employee Ref ID is omitted).",
        UIHint = InputUIHints.SingleLine
    )]
    public Input<string?> UserId { get; set; } = default!;

    [Input(
        DisplayName = "Document Type Code",
        Description = "Optional document type code used to match document-scoped delegations.",
        UIHint = InputUIHints.SingleLine
    )]
    public Input<string?> DocumentTypeCode { get; set; } = default!;

    [Input(
        DisplayName = "Fallback To OU Manager",
        Description = "If true, crawls up the OU hierarchy when no direct reporting manager is found.",
        DefaultValue = true
    )]
    public Input<bool> FallbackToOuManager { get; set; } = new(true);

    [Input(
        DisplayName = "Climb To First Active",
        Description = "If true, climbs past inactive positions in the direct reporting line.",
        DefaultValue = true
    )]
    public Input<bool> ClimbToFirstActive { get; set; } = new(true);

    [Input(
        DisplayName = "As Of (UTC)",
        Description = "Optional UTC timestamp used for validity and delegation checks.",
        UIHint = InputUIHints.SingleLine
    )]
    public Input<DateTimeOffset?> AsOfUtc { get; set; } = default!;

    protected override async ValueTask ExecuteAsync(ActivityExecutionContext context)
    {
        ArgumentNullException.ThrowIfNull(context);

        var service = context.GetRequiredService<IEmployeeDirectoryService>();
        var empRef = WorkflowJsonHelper.NormalizeOptional(EmployeeRefId.GetOrDefault(context));
        var userId = WorkflowJsonHelper.NormalizeOptional(UserId.GetOrDefault(context));
        var documentTypeCode = WorkflowJsonHelper.NormalizeOptional(DocumentTypeCode.GetOrDefault(context));
        var fallbackToOuManager = FallbackToOuManager.GetOrDefault(context, static () => true);
        var climbToFirstActive = ClimbToFirstActive.GetOrDefault(context, static () => true);
        var asOfUtc = AsOfUtc.GetOrDefault(context);

        EmployeeManagerResolutionDto? result;
        if (!string.IsNullOrWhiteSpace(empRef))
        {
            result = await service.ResolveEffectiveManagerAsync(
                empRef,
                documentTypeCode,
                fallbackToOuManager,
                climbToFirstActive,
                asOfUtc,
                context.CancellationToken).ConfigureAwait(false);
        }
        else if (!string.IsNullOrWhiteSpace(userId))
        {
            result = await service.ResolveEffectiveManagerByUserIdAsync(
                userId,
                documentTypeCode,
                fallbackToOuManager,
                climbToFirstActive,
                asOfUtc,
                context.CancellationToken).ConfigureAwait(false);
        }
        else
        {
            throw new ArgumentException("Either EmployeeRefId or UserId must be provided.");
        }

        SetOutputs(context, result);
    }
}

[Activity(
    Category = EmployeesActivityConstants.Category,
    Version = 1,
    DisplayName = "Resolve Employee Approval Chain",
    Description = "Resolves the multi-step upward approval chain with concrete approver employees for an employee."
)]
public class ResolveEmployeeApprovalChain : ListActivityBase<EmployeeApprovalStepDto>
{
    [Input(
        DisplayName = "Employee Ref ID",
        Description = "The ReferenceId of the requester employee.",
        UIHint = InputUIHints.SingleLine
    )]
    public Input<string> EmployeeRefId { get; set; } = default!;

    [Input(
        DisplayName = "Document Type Code",
        Description = "Optional document type code used to match document-scoped delegations.",
        UIHint = InputUIHints.SingleLine
    )]
    public Input<string?> DocumentTypeCode { get; set; } = default!;

    [Input(
        DisplayName = "Max Depth",
        Description = "Maximum number of approval steps to resolve.",
        DefaultValue = 15,
        UIHint = InputUIHints.SingleLine
    )]
    public Input<int> MaxDepth { get; set; } = new(15);

    [Input(
        DisplayName = "Fallback To OU Manager",
        Description = "If true, falls back to crawling up the OU hierarchy when no active direct reporting chain exists.",
        DefaultValue = true
    )]
    public Input<bool> FallbackToOuManager { get; set; } = new(true);

    [Input(
        DisplayName = "As Of (UTC)",
        Description = "Optional UTC timestamp used for validity and delegation checks.",
        UIHint = InputUIHints.SingleLine
    )]
    public Input<DateTimeOffset?> AsOfUtc { get; set; } = default!;

    [Output(Description = "First approval step (EmployeeApprovalStepDto?), or null when empty.")]
    public Output<EmployeeApprovalStepDto?> FirstStep { get; set; } = default!;

    [Output(Description = "Identity UserId of the first approver employee at step 1 (string?), or null.")]
    public Output<string?> FirstApproverUserId { get; set; } = default!;

    protected override async ValueTask ExecuteAsync(ActivityExecutionContext context)
    {
        ArgumentNullException.ThrowIfNull(context);

        var service = context.GetRequiredService<IEmployeeDirectoryService>();
        var empRef = WorkflowJsonHelper.RequireNonEmpty(EmployeeRefId.GetOrDefault(context), nameof(EmployeeRefId));
        var documentTypeCode = WorkflowJsonHelper.NormalizeOptional(DocumentTypeCode.GetOrDefault(context));
        var maxDepth = MaxDepth.GetOrDefault(context, static () => 15);
        var fallbackToOuManager = FallbackToOuManager.GetOrDefault(context, static () => true);
        var asOfUtc = AsOfUtc.GetOrDefault(context);

        var chain = await service.ResolveApprovalChainAsync(
            empRef,
            documentTypeCode,
            maxDepth,
            fallbackToOuManager,
            asOfUtc,
            context.CancellationToken).ConfigureAwait(false);

        SetListResult(context, chain);
        var first = chain.Count > 0 ? chain[0] : null;
        FirstStep.Set(context, first);
        FirstApproverUserId.Set(context, first is { EffectiveApproverEmployees.Count: > 0 }
            ? first.EffectiveApproverEmployees[0].UserId
            : null);
    }
}

[Activity(
    Category = EmployeesActivityConstants.Category,
    Version = 1,
    DisplayName = "Resolve Employee Manager By Approval Limit",
    Description = "Finds the first manager in an employee's chain of command whose position meets the required financial approval limit."
)]
public class ResolveEmployeeManagerByApprovalLimit : EmployeeManagerResolutionActivityBase
{
    [Input(
        DisplayName = "Employee Ref ID",
        Description = "The ReferenceId of the requester employee.",
        UIHint = InputUIHints.SingleLine
    )]
    public Input<string> EmployeeRefId { get; set; } = default!;

    [Input(
        DisplayName = "Required Amount",
        Description = "Minimum approval limit amount required.",
        UIHint = InputUIHints.SingleLine
    )]
    public Input<decimal> RequiredAmount { get; set; } = default!;

    [Input(
        DisplayName = "Currency",
        Description = "3-letter ISO currency code (e.g., THB, USD).",
        UIHint = InputUIHints.SingleLine
    )]
    public Input<string> Currency { get; set; } = default!;

    [Input(
        DisplayName = "Document Type Code",
        Description = "Optional document type code used to match document-scoped delegations.",
        UIHint = InputUIHints.SingleLine
    )]
    public Input<string?> DocumentTypeCode { get; set; } = default!;

    [Input(
        DisplayName = "Fallback To OU Manager",
        Description = "If true, also checks the OU leadership hierarchy.",
        DefaultValue = true
    )]
    public Input<bool> FallbackToOuManager { get; set; } = new(true);

    [Input(
        DisplayName = "As Of (UTC)",
        Description = "Optional UTC timestamp used for validity and delegation checks.",
        UIHint = InputUIHints.SingleLine
    )]
    public Input<DateTimeOffset?> AsOfUtc { get; set; } = default!;

    protected override async ValueTask ExecuteAsync(ActivityExecutionContext context)
    {
        ArgumentNullException.ThrowIfNull(context);

        var service = context.GetRequiredService<IEmployeeDirectoryService>();
        var empRef = WorkflowJsonHelper.RequireNonEmpty(EmployeeRefId.GetOrDefault(context), nameof(EmployeeRefId));
        var requiredAmount = RequiredAmount.GetOrDefault(context);
        var currency = WorkflowJsonHelper.RequireNonEmpty(Currency.GetOrDefault(context), nameof(Currency));
        var documentTypeCode = WorkflowJsonHelper.NormalizeOptional(DocumentTypeCode.GetOrDefault(context));
        var fallbackToOuManager = FallbackToOuManager.GetOrDefault(context, static () => true);
        var asOfUtc = AsOfUtc.GetOrDefault(context);

        var result = await service.ResolveManagerByApprovalLimitAsync(
            empRef,
            requiredAmount,
            currency,
            documentTypeCode,
            fallbackToOuManager,
            asOfUtc,
            context.CancellationToken).ConfigureAwait(false);

        SetOutputs(context, result);
    }
}

[Activity(
    Category = EmployeesActivityConstants.Category,
    Version = 1,
    DisplayName = "Get Employee Direct Reports",
    Description = "Resolves direct report employees beneath a manager employee."
)]
public class GetEmployeeDirectReports : EmployeeListResolutionActivityBase
{
    [Input(
        DisplayName = "Manager Employee Ref ID",
        Description = "The ReferenceId of the manager employee.",
        UIHint = InputUIHints.SingleLine
    )]
    public Input<string> ManagerEmployeeRefId { get; set; } = default!;

    [Input(
        DisplayName = "Include Acting",
        Description = "If true, includes employees in temporary Acting assignments on subordinate positions.",
        DefaultValue = false
    )]
    public Input<bool> IncludeActing { get; set; } = new(false);

    [Input(
        DisplayName = "As Of (UTC)",
        Description = "Optional UTC timestamp to evaluate validity.",
        UIHint = InputUIHints.SingleLine
    )]
    public Input<DateTimeOffset?> AsOfUtc { get; set; } = default!;

    protected override async ValueTask ExecuteAsync(ActivityExecutionContext context)
    {
        ArgumentNullException.ThrowIfNull(context);

        var service = context.GetRequiredService<IEmployeeDirectoryService>();
        var managerRef = WorkflowJsonHelper.RequireNonEmpty(ManagerEmployeeRefId.GetOrDefault(context), nameof(ManagerEmployeeRefId));
        var includeActing = IncludeActing.GetOrDefault(context);
        var asOfUtc = AsOfUtc.GetOrDefault(context);

        var reports = await service.GetDirectReportEmployeesAsync(
            managerRef,
            includeActing,
            asOfUtc,
            context.CancellationToken).ConfigureAwait(false);

        SetOutputs(context, reports);
    }
}

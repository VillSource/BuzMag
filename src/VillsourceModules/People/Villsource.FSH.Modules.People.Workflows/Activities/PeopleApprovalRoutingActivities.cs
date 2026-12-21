using Elsa.Extensions;
using Elsa.Workflows;
using Elsa.Workflows.Attributes;
using Elsa.Workflows.Models;
using Elsa.Workflows.UIHints;
using Villsource.FSH.Modules.People.Contracts.Services;
using Villsource.FSH.Modules.People.Contracts.Services.Dtos;
using Villsource.FSH.Modules.People.Workflows.Activities.Base;
using Villsource.FSH.Modules.People.Workflows.Constants;
using Villsource.Modules.Elsa.Core.Activities.Base;
using Villsource.Modules.Elsa.Core.Helpers;

namespace Villsource.FSH.Modules.People.Workflows.Activities;

[Activity(
    Category = PeopleActivityConstants.Category,
    Version = 1,
    DisplayName = "Resolve Effective Manager Approver",
    Description = "Resolves the effective manager Position and human approver User IDs for a requester Person (including active delegations)."
)]
public sealed class ResolveEffectiveManagerApprover : HumanApproverResolutionActivityBase
{
    [Input(DisplayName = "Requester Person Ref ID", UIHint = InputUIHints.SingleLine)]
    public Input<string> RequesterPersonRefId { get; set; } = default!;

    [Input(DisplayName = "Legal Entity Ref ID (Optional)", UIHint = InputUIHints.SingleLine)]
    public Input<string?> LegalEntityRefId { get; set; } = default!;

    [Input(DisplayName = "Document Type Code (Optional)", UIHint = InputUIHints.SingleLine)]
    public Input<string?> DocumentTypeCode { get; set; } = default!;

    [Input(DisplayName = "Fallback To OU Manager", DefaultValue = true)]
    public Input<bool> FallbackToOuManager { get; set; } = new(true);

    [Input(DisplayName = "As Of (UTC)", UIHint = InputUIHints.SingleLine)]
    public Input<DateTimeOffset?> AsOfUtc { get; set; } = default!;

    protected override async ValueTask ExecuteAsync(ActivityExecutionContext context)
    {
        ArgumentNullException.ThrowIfNull(context);
        var service = context.GetRequiredService<IPeopleDirectoryService>();
        var personRef = WorkflowJsonHelper.RequireNonEmpty(RequesterPersonRefId.GetOrDefault(context), nameof(RequesterPersonRefId));

        var result = await service.ResolveEffectiveManagerAsync(
                requesterPersonRefId: personRef,
                legalEntityRefId: LegalEntityRefId.GetOrDefault(context),
                documentTypeCode: DocumentTypeCode.GetOrDefault(context),
                fallbackToOuManager: FallbackToOuManager.GetOrDefault(context),
                climbToFirstActive: true,
                asOfUtc: AsOfUtc.GetOrDefault(context),
                cancellationToken: context.CancellationToken)
            .ConfigureAwait(false);

        SetOutputs(context, result);
    }
}

[Activity(
    Category = PeopleActivityConstants.Category,
    Version = 1,
    DisplayName = "Resolve Effective Manager By User ID",
    Description = "Resolves the effective manager Position and human approver User IDs starting from the requester's Identity User ID."
)]
public sealed class ResolveEffectiveManagerByUserId : HumanApproverResolutionActivityBase
{
    [Input(DisplayName = "Requester User ID", UIHint = InputUIHints.SingleLine)]
    public Input<string> RequesterUserId { get; set; } = default!;

    [Input(DisplayName = "Legal Entity Ref ID (Optional)", UIHint = InputUIHints.SingleLine)]
    public Input<string?> LegalEntityRefId { get; set; } = default!;

    [Input(DisplayName = "Document Type Code (Optional)", UIHint = InputUIHints.SingleLine)]
    public Input<string?> DocumentTypeCode { get; set; } = default!;

    [Input(DisplayName = "As Of (UTC)", UIHint = InputUIHints.SingleLine)]
    public Input<DateTimeOffset?> AsOfUtc { get; set; } = default!;

    protected override async ValueTask ExecuteAsync(ActivityExecutionContext context)
    {
        ArgumentNullException.ThrowIfNull(context);
        var service = context.GetRequiredService<IPeopleDirectoryService>();
        var userId = WorkflowJsonHelper.RequireNonEmpty(RequesterUserId.GetOrDefault(context), nameof(RequesterUserId));

        var result = await service.ResolveEffectiveManagerByUserIdAsync(
                requesterUserId: userId,
                legalEntityRefId: LegalEntityRefId.GetOrDefault(context),
                documentTypeCode: DocumentTypeCode.GetOrDefault(context),
                asOfUtc: AsOfUtc.GetOrDefault(context),
                cancellationToken: context.CancellationToken)
            .ConfigureAwait(false);

        SetOutputs(context, result);
    }
}

[Activity(
    Category = PeopleActivityConstants.Category,
    Version = 1,
    DisplayName = "Resolve Human Approval Chain",
    Description = "Resolves the multi-step upward approval chain with human approver workers and User IDs at every step."
)]
public sealed class ResolveHumanApprovalChain : ListActivityBase<ResolvedHumanApprovalStepDto>
{
    [Input(DisplayName = "Requester Person Ref ID", UIHint = InputUIHints.SingleLine)]
    public Input<string> RequesterPersonRefId { get; set; } = default!;

    [Input(DisplayName = "Legal Entity Ref ID (Optional)", UIHint = InputUIHints.SingleLine)]
    public Input<string?> LegalEntityRefId { get; set; } = default!;

    [Input(DisplayName = "Document Type Code (Optional)", UIHint = InputUIHints.SingleLine)]
    public Input<string?> DocumentTypeCode { get; set; } = default!;

    [Input(DisplayName = "Max Depth", DefaultValue = 15)]
    public Input<int> MaxDepth { get; set; } = new(15);

    [Input(DisplayName = "As Of (UTC)", UIHint = InputUIHints.SingleLine)]
    public Input<DateTimeOffset?> AsOfUtc { get; set; } = default!;

    protected override async ValueTask ExecuteAsync(ActivityExecutionContext context)
    {
        ArgumentNullException.ThrowIfNull(context);
        var service = context.GetRequiredService<IPeopleDirectoryService>();
        var personRef = WorkflowJsonHelper.RequireNonEmpty(RequesterPersonRefId.GetOrDefault(context), nameof(RequesterPersonRefId));
        var maxDepth = MaxDepth.GetOrDefault(context);

        var steps = await service.ResolveApprovalChainAsync(
                requesterPersonRefId: personRef,
                legalEntityRefId: LegalEntityRefId.GetOrDefault(context),
                documentTypeCode: DocumentTypeCode.GetOrDefault(context),
                maxDepth: maxDepth <= 0 ? 15 : maxDepth,
                asOfUtc: AsOfUtc.GetOrDefault(context),
                cancellationToken: context.CancellationToken)
            .ConfigureAwait(false);

        SetListResult(context, steps);
    }
}

[Activity(
    Category = PeopleActivityConstants.Category,
    Version = 1,
    DisplayName = "Resolve Approver By Financial Limit",
    Description = "Climbs the chain of command until finding the first active manager meeting the required financial approval amount, returning their User ID."
)]
public sealed class ResolveApproverByAmountLimit : HumanApproverResolutionActivityBase
{
    [Input(DisplayName = "Requester Person Ref ID", UIHint = InputUIHints.SingleLine)]
    public Input<string> RequesterPersonRefId { get; set; } = default!;

    [Input(DisplayName = "Required Amount")]
    public Input<decimal> RequiredAmount { get; set; } = default!;

    [Input(DisplayName = "Currency (ISO-3)", UIHint = InputUIHints.SingleLine)]
    public Input<string> Currency { get; set; } = default!;

    [Input(DisplayName = "Legal Entity Ref ID (Optional)", UIHint = InputUIHints.SingleLine)]
    public Input<string?> LegalEntityRefId { get; set; } = default!;

    [Input(DisplayName = "Document Type Code (Optional)", UIHint = InputUIHints.SingleLine)]
    public Input<string?> DocumentTypeCode { get; set; } = default!;

    [Input(DisplayName = "As Of (UTC)", UIHint = InputUIHints.SingleLine)]
    public Input<DateTimeOffset?> AsOfUtc { get; set; } = default!;

    protected override async ValueTask ExecuteAsync(ActivityExecutionContext context)
    {
        ArgumentNullException.ThrowIfNull(context);
        var service = context.GetRequiredService<IPeopleDirectoryService>();
        var personRef = WorkflowJsonHelper.RequireNonEmpty(RequesterPersonRefId.GetOrDefault(context), nameof(RequesterPersonRefId));
        var currency = WorkflowJsonHelper.RequireNonEmpty(Currency.GetOrDefault(context), nameof(Currency));

        var result = await service.ResolveApproverByAmountLimitAsync(
                requesterPersonRefId: personRef,
                requiredAmount: RequiredAmount.GetOrDefault(context),
                currency: currency,
                legalEntityRefId: LegalEntityRefId.GetOrDefault(context),
                documentTypeCode: DocumentTypeCode.GetOrDefault(context),
                asOfUtc: AsOfUtc.GetOrDefault(context),
                cancellationToken: context.CancellationToken)
            .ConfigureAwait(false);

        SetOutputs(context, result);
    }
}

[Activity(
    Category = PeopleActivityConstants.Category,
    Version = 1,
    DisplayName = "Resolve Approver By Min Job Grade",
    Description = "Climbs the chain of command until finding the first active manager meeting the minimum Job Grade rank or level category."
)]
public sealed class ResolveApproverByMinJobGrade : HumanApproverResolutionActivityBase
{
    [Input(DisplayName = "Requester Person Ref ID", UIHint = InputUIHints.SingleLine)]
    public Input<string> RequesterPersonRefId { get; set; } = default!;

    [Input(DisplayName = "Min Rank Order (Optional)")]
    public Input<int?> MinRankOrder { get; set; } = default!;

    [Input(DisplayName = "Min Job Level Category (Optional)", UIHint = InputUIHints.SingleLine)]
    public Input<string?> MinJobLevelCategory { get; set; } = default!;

    [Input(DisplayName = "Legal Entity Ref ID (Optional)", UIHint = InputUIHints.SingleLine)]
    public Input<string?> LegalEntityRefId { get; set; } = default!;

    [Input(DisplayName = "Document Type Code (Optional)", UIHint = InputUIHints.SingleLine)]
    public Input<string?> DocumentTypeCode { get; set; } = default!;

    [Input(DisplayName = "As Of (UTC)", UIHint = InputUIHints.SingleLine)]
    public Input<DateTimeOffset?> AsOfUtc { get; set; } = default!;

    protected override async ValueTask ExecuteAsync(ActivityExecutionContext context)
    {
        ArgumentNullException.ThrowIfNull(context);
        var service = context.GetRequiredService<IPeopleDirectoryService>();
        var personRef = WorkflowJsonHelper.RequireNonEmpty(RequesterPersonRefId.GetOrDefault(context), nameof(RequesterPersonRefId));

        var result = await service.ResolveApproverByMinJobGradeAsync(
                requesterPersonRefId: personRef,
                minRankOrder: MinRankOrder.GetOrDefault(context),
                minJobLevelCategory: MinJobLevelCategory.GetOrDefault(context),
                legalEntityRefId: LegalEntityRefId.GetOrDefault(context),
                documentTypeCode: DocumentTypeCode.GetOrDefault(context),
                asOfUtc: AsOfUtc.GetOrDefault(context),
                cancellationToken: context.CancellationToken)
            .ConfigureAwait(false);

        SetOutputs(context, result);
    }
}

[Activity(
    Category = PeopleActivityConstants.Category,
    Version = 1,
    DisplayName = "Get Direct Report Workers",
    Description = "Resolves direct report workers beneath a manager Person."
)]
public sealed class GetDirectReportWorkers : WorkerListResolutionActivityBase
{
    [Input(DisplayName = "Manager Person Ref ID", UIHint = InputUIHints.SingleLine)]
    public Input<string> ManagerPersonRefId { get; set; } = default!;

    [Input(DisplayName = "Legal Entity Ref ID (Optional)", UIHint = InputUIHints.SingleLine)]
    public Input<string?> LegalEntityRefId { get; set; } = default!;

    [Input(DisplayName = "Include Acting", DefaultValue = false)]
    public Input<bool> IncludeActing { get; set; } = new(false);

    [Input(DisplayName = "As Of (UTC)", UIHint = InputUIHints.SingleLine)]
    public Input<DateTimeOffset?> AsOfUtc { get; set; } = default!;

    protected override async ValueTask ExecuteAsync(ActivityExecutionContext context)
    {
        ArgumentNullException.ThrowIfNull(context);
        var service = context.GetRequiredService<IPeopleDirectoryService>();
        var managerRef = WorkflowJsonHelper.RequireNonEmpty(ManagerPersonRefId.GetOrDefault(context), nameof(ManagerPersonRefId));

        var workers = await service.GetDirectReportWorkersAsync(
                managerPersonRefId: managerRef,
                legalEntityRefId: LegalEntityRefId.GetOrDefault(context),
                includeActing: IncludeActing.GetOrDefault(context),
                asOfUtc: AsOfUtc.GetOrDefault(context),
                cancellationToken: context.CancellationToken)
            .ConfigureAwait(false);

        SetOutputs(context, workers);
    }
}

using System.Globalization;
using System.Text.Json.Nodes;
using Elsa.Extensions;
using Elsa.Scheduling.Activities;
using Elsa.Workflows;
using Elsa.Workflows.Activities;
using Elsa.Workflows.Activities.StateMachine.Activities;
using Elsa.Workflows.Activities.StateMachine.Models;
using Elsa.Workflows.Memory;
using Elsa.Workflows.Models;
using Villsource.BuzMag.Approval.Contracts.Constants;
using Villsource.BuzMag.Approval.Contracts.Dtos;
using Villsource.BuzMag.Approval.Workflows.Activities;
using Villsource.BuzMag.Approval.Workflows.Activities.Approvers;

namespace Villsource.BuzMag.Approval.Workflows.Examples;

/// <summary>
/// Read-only State Machine reference template illustrating auto-approval thresholds,
/// <see cref="OpenReview"/> + <see cref="WaitAction"/> custom clarification loops,
/// competing 48-hour <see cref="Delay"/> escalation, and a multi-resolver <see cref="ParallelReview"/> committee.
/// </summary>
public sealed partial class PurchaseApprovalStateMachineWorkflow : WorkflowBase
{
    public const string WorkflowDefinitionId = "example-approval-statemachine";

    private const string AskClarificationMetadataJson =
        """
        {
          "label": "Ask Clarification",
          "variant": "warning",
          "icon": "help-circle",
          "order": 20,
          "requiresComment": true,
          "fields": [
            {
              "name": "topic",
              "label": "Clarification Topic",
              "type": "string",
              "required": true
            }
          ]
        }
        """;

    private const string SubmitClarificationMetadataJson =
        """
        {
          "label": "Submit Clarification",
          "variant": "primary",
          "icon": "send",
          "order": 10,
          "requiresComment": true,
          "fields": []
        }
        """;

    protected override void Build(IWorkflowBuilder builder)
    {
        ArgumentNullException.ThrowIfNull(builder);

        builder.DefinitionId = WorkflowDefinitionId;
        builder.Name = "[Example · State Machine] Purchase Approval with Escalation & Parallel Committee";
        builder.Description = "State Machine approval workflow featuring auto-approval for low amounts, manager review with custom clarification loop, 48h SLA escalation, and a Finance Committee parallel quorum review.";
        builder.AsReadonly();

        Variable<object?> totalAmount = builder.WithVariable<object?>("totalAmount", 0m);
        Variable<IReadOnlyList<ApproverTargetDto>> managerApprovers =
            builder.WithVariable<IReadOnlyList<ApproverTargetDto>>("managerApprovers", []);
        Variable<IReadOnlyList<ApproverTargetDto>> fallbackApprovers =
            builder.WithVariable<IReadOnlyList<ApproverTargetDto>>("fallbackApprovers", []);
        Variable<IReadOnlyList<ApproverTargetDto>> clarificationTargets =
            builder.WithVariable<IReadOnlyList<ApproverTargetDto>>("clarificationTargets", []);
        Variable<IReadOnlyList<ApproverTargetDto>> committeeApprovers =
            builder.WithVariable<IReadOnlyList<ApproverTargetDto>>("committeeApprovers", []);
        Variable<string> committeeDecision = builder.WithVariable<string>("committeeDecision", string.Empty);
        Variable<JsonObject?> clarificationInput = builder.WithVariable<JsonObject?>("clarificationInput", null);

        builder.Root = new StateMachine
        {
            InitialState = "Evaluate",
            States = BuildStates(
                totalAmount,
                managerApprovers,
                clarificationTargets,
                committeeApprovers,
                committeeDecision),
            Transitions = BuildTransitions(
                totalAmount,
                fallbackApprovers,
                committeeDecision,
                clarificationInput),
        };
    }

    private static decimal ToDecimal(object? value)
    {
        return value switch
        {
            decimal d => d,
            int i => i,
            long l => l,
            double dbl => (decimal)dbl,
            string s when decimal.TryParse(s, NumberStyles.Any, CultureInfo.InvariantCulture, out decimal parsed) => parsed,
            _ => 0m,
        };
    }
}

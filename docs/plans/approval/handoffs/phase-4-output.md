# Phase 4 Handoff Output — Prime Elsa Activities, Grouped Approver Nodes & Read-Only C# Example Workflows

## 1. Build Status

- `dotnet build src/VillsourceModules/Approval/Villsource.BuzMag.Approval.Workflows/Villsource.BuzMag.Approval.Workflows.csproj` (Debug): **Exit code 0 — 0 Warning(s), 0 Error(s)**.
- `dotnet build src/VillsourceModules/Elsa/Villsource.BuzMag.Elsa/Villsource.BuzMag.Elsa.csproj` (Debug): **Exit code 0 — 0 Warning(s), 0 Error(s)**.
- `dotnet build src/Villsource.BuzMag.slnx` (Debug, full solution): **Exit code 0 — 0 Warning(s), 0 Error(s)** (`Time Elapsed 00:01:08.33`).

---

## 2. Created / Modified Files List

### Created (`src/VillsourceModules/Approval/Villsource.BuzMag.Approval.Workflows/`)
- `src/VillsourceModules/Approval/Villsource.BuzMag.Approval.Workflows/Villsource.BuzMag.Approval.Workflows.csproj`
- `src/VillsourceModules/Approval/Villsource.BuzMag.Approval.Workflows/ApprovalWorkflowMarker.cs`
- `src/VillsourceModules/Approval/Villsource.BuzMag.Approval.Workflows/Extension.cs`
- `src/VillsourceModules/Approval/Villsource.BuzMag.Approval.Workflows/Constants/ApprovalActivityConstants.cs`
- `src/VillsourceModules/Approval/Villsource.BuzMag.Approval.Workflows/UIHandlers/AwaitReviewModeOptionsProvider.cs`
- `src/VillsourceModules/Approval/Villsource.BuzMag.Approval.Workflows/UIHandlers/ParallelReviewRuleOptionsProvider.cs`
- `src/VillsourceModules/Approval/Villsource.BuzMag.Approval.Workflows/Activities/Internal/ApprovalActivityJsonHelper.cs`
- `src/VillsourceModules/Approval/Villsource.BuzMag.Approval.Workflows/Activities/Approvers/ApproverResolutionBase.cs`
- `src/VillsourceModules/Approval/Villsource.BuzMag.Approval.Workflows/Activities/Approvers/DirectApprover.cs`
- `src/VillsourceModules/Approval/Villsource.BuzMag.Approval.Workflows/Activities/Approvers/DocumentApprover.cs`
- `src/VillsourceModules/Approval/Villsource.BuzMag.Approval.Workflows/Activities/Approvers/ManagerApprover.cs`
- `src/VillsourceModules/Approval/Villsource.BuzMag.Approval.Workflows/Activities/Approvers/OrgUnitApprover.cs`
- `src/VillsourceModules/Approval/Villsource.BuzMag.Approval.Workflows/Activities/Approvers/ReportingChainApprover.cs`
- `src/VillsourceModules/Approval/Villsource.BuzMag.Approval.Workflows/Activities/Approvers/AuthorityLimitApprover.cs`
- `src/VillsourceModules/Approval/Villsource.BuzMag.Approval.Workflows/Activities/ReadPayload.cs`
- `src/VillsourceModules/Approval/Villsource.BuzMag.Approval.Workflows/Activities/AwaitReview.cs`
- `src/VillsourceModules/Approval/Villsource.BuzMag.Approval.Workflows/Activities/ParallelReview.cs`
- `src/VillsourceModules/Approval/Villsource.BuzMag.Approval.Workflows/Activities/OpenReview.cs`
- `src/VillsourceModules/Approval/Villsource.BuzMag.Approval.Workflows/Activities/WaitAction.cs`
- `src/VillsourceModules/Approval/Villsource.BuzMag.Approval.Workflows/Activities/SetStatus.cs`
- `src/VillsourceModules/Approval/Villsource.BuzMag.Approval.Workflows/Activities/EscalateReview.cs`
- `src/VillsourceModules/Approval/Villsource.BuzMag.Approval.Workflows/Activities/RecordLog.cs`
- `src/VillsourceModules/Approval/Villsource.BuzMag.Approval.Workflows/Activities/SendNotice.cs`
- `src/VillsourceModules/Approval/Villsource.BuzMag.Approval.Workflows/Activities/CompleteApproval.cs`
- `src/VillsourceModules/Approval/Villsource.BuzMag.Approval.Workflows/Handlers/ElsaWorkflowTerminationSafetyNetHandler.cs`
- `src/VillsourceModules/Approval/Villsource.BuzMag.Approval.Workflows/Examples/PurchaseApprovalStateMachineWorkflow.cs`
- `src/VillsourceModules/Approval/Villsource.BuzMag.Approval.Workflows/Examples/ProjectDocumentFlowchartWorkflow.cs`
- `src/VillsourceModules/Approval/Villsource.BuzMag.Approval.Workflows/Examples/LeaveApprovalSequenceWorkflow.cs`

### Modified
- `src/Villsource.BuzMag.slnx` (added `Villsource.BuzMag.Approval.Workflows.csproj` under `/VillsourceModules/Approval/`)
- `src/VillsourceModules/Elsa/Villsource.BuzMag.Elsa/Villsource.BuzMag.Elsa.csproj` (added project reference to `Villsource.BuzMag.Approval.Workflows.csproj`)
- `src/VillsourceModules/Elsa/Villsource.BuzMag.Elsa/ElsaConfigExtension.cs` (registered `elsa.AddApprovalWorkflowsModule()`)

---

## 3. Catalog of Registered Elsa Activities & Example Workflows

All 16 activities are registered under namespace `Villsource.BuzMag.Approval` (`Version = 1`) via `elsa.AddApprovalWorkflowsModule()` in `Villsource.BuzMag.Approval.Workflows.Extension`.

### 3.1 Grouped Approver Resolver Activities (Category: `Approval · Approvers`)

All 6 derive from `ApproverResolutionBase : CodeActivity<IReadOnlyList<ApproverTargetDto>>`, expose optional `MergeWith` (`Order = 99`) for chaining without a separate Merge node, and expose `Found` (`Output<bool>`).

| # | Class Name | Studio Display Name | Category | Primary Inputs |
|---|---|---|---|---|
| 1 | `DirectApprover` | `Direct Approver` | `Approval · Approvers` | `Kind` (`User`/`Person`/`Position`), `TargetIds`, `IncludeActing`, `DocumentTypeCode` |
| 2 | `DocumentApprover` | `Document Actor Approver` | `Approval · Approvers` | `Role` (`Anchor`/`Initiator`) |
| 3 | `ManagerApprover` | `Manager Approver` | `Approval · Approvers` | `Kind` (`EffectiveManager`/`DirectManager`/`DottedLineManager`), `Subject`, `FallbackToOrgUnit`, `IncludeDelegates` |
| 4 | `OrgUnitApprover` | `Org Unit Approver` | `Approval · Approvers` | `Scope` (`SubjectOrgUnit`/`AncestorOrgUnit`/`SpecificOrgUnit`), `Subject`, `OrgUnitRefId`, `AncestorLevel`, `IncludeDelegates` |
| 5 | `ReportingChainApprover` | `Reporting Line Approver` | `Approval · Approvers` | `Mode` (`AnyInReportingLine`/`MinJobGrade`), `Subject`, `MinRankOrder`, `MinLevelCategory`, `MaxDepth`, `IncludeDelegates` |
| 6 | `AuthorityLimitApprover` | `Authority Limit Approver` | `Approval · Approvers` | `Amount`, `Currency` (default `"THB"`), `Subject`, `IncludeDelegates` |

### 3.2 Prime Approval Lifecycle Activities (Category: `Approval`)

| # | Class Name | Studio Display Name | Category | Base / Outcomes | Key Behavior |
|---|---|---|---|---|---|
| 1 | `ReadPayload` | `Read Payload` | `Approval` | `CodeActivity<object?>` | Reads dot-path payload field via `IApprovalRuntimeBridge.ReadPayloadFieldAsync`; outputs `Result` and `Found`. |
| 2 | `AwaitReview` | `Await Review` | `Approval` | `Activity<string>` (`[FlowNode("Approve", "Reject", "Return", "NoApprover", "Done")]`) | Universal blocking sequential / first-responder review (`AwaitReviewModeOptionsProvider`); creates auto-burn bookmark, opens stage, completes with `(outcome, "Done")` or `("NoApprover", "Done")`. Outputs `Result`, `ActorUserId`, `ActorPersonRefId`, `Comment`, `ActionInput` (`JsonObject?`). |
| 3 | `ParallelReview` | `Parallel Review` | `Approval` | `Activity<string>` (`[FlowNode("Approve", "Reject", "Return", "NoApprover", "Done")]`) | Concurrent multi-reviewer quorum stage (`ParallelReviewRuleOptionsProvider`); supports `ParallelAll`, `ParallelQuorum`, `ParallelPercent`, `ParallelCollectAll`, and explicit `ShortCircuitActions` (`[]` disables short-circuiting). Outputs `Result`, `ApprovedCount`, `RejectedCount`, `Reviews` (`JsonArray?`). |
| 4 | `OpenReview` | `Open Review` | `Approval` | `CodeActivity<string>` | Non-blocking stage opener (`BookmarkId = null`) for `StateMachine` `State.Entry`; outputs `StageRefId`. |
| 5 | `WaitAction` | `Wait Action` | `Approval` | `Activity<JsonObject?>` | `StateMachine` transition trigger; creates auto-burn bookmark and binds action key + UI metadata via `BindStageActionTriggerAsync`. Outputs `Result` (`JsonObject?`), `ActorUserId`, `Comment`. |
| 6 | `SetStatus` | `Set Status` | `Approval` | `CodeActivity` | Updates `ApprovalDocument.BusinessStatus` and optional stage name/event notification. |
| 7 | `EscalateReview` | `Escalate Review` | `Approval` | `CodeActivity<bool>` | Reassigns pending reviews on the active stage; defaults `FallbackApprovers` to `OrgUnitApproverScope.SubjectOrgUnit` of `Anchor` when unset. |
| 8 | `RecordLog` | `Record Log` | `Approval` | `CodeActivity` | Appends a system/auto-decision entry to the document timeline (`AppendSystemLogAsync`). |
| 9 | `SendNotice` | `Send Notice` | `Approval` | `CodeActivity` | Requests an approval notice for `Anchor`, `Initiator`, `Both`, or `SpecificTargets`. |
| 10 | `CompleteApproval` | `Complete Approval` | `Approval` | `CodeActivity` | Finalizes the `ApprovalDocument` with terminal outcome, optional comment, and optional result payload JSON. |

### 3.3 Registered UI Handlers, Variable Types & Safety-Net Handler

- **UI Property Handlers (`IPropertyUIHandler`)**:
  - `AwaitReviewModeOptionsProvider` (`Single`, `FirstResponder`)
  - `ParallelReviewRuleOptionsProvider` (`ParallelAll`, `ParallelQuorum`, `ParallelPercent`, `ParallelCollectAll`)
- **Registered Variable Types/Aliases**:
  - `ApproverTargetDto`, `ApprovalExecutionContextDto`, `ApprovalResumeStimulus` (Category: `Approval`)
- **Elsa Termination Safety-Net Handler**:
  - `ElsaWorkflowTerminationSafetyNetHandler` implements `Elsa.Mediator.Contracts.INotificationHandler<WorkflowInstanceSaved>` and `INotificationHandler<WorkflowFinished>`, forwarding `WorkflowSubStatus.Faulted` and `WorkflowSubStatus.Cancelled` to scoped `IApprovalRuntimeBridge.HandleEngineTerminationSafetyNetAsync(...)`.

### 3.4 Read-Only C# Example Workflows (`builder.AsReadonly()`)

| # | Class Name | Workflow Kind | `DefinitionId` | Studio Name |
|---|---|---|---|---|
| 1 | `PurchaseApprovalStateMachineWorkflow` | `StateMachine` (Highlighted) | `example-approval-statemachine` | `[Example · State Machine] Purchase Approval with Escalation & Parallel Committee` |
| 2 | `ProjectDocumentFlowchartWorkflow` | `Flowchart` | `example-approval-flowchart` | `[Example · Flowchart] Project Document Parallel Peer Review` |
| 3 | `LeaveApprovalSequenceWorkflow` | `Sequence` | `example-approval-sequence` | `[Example · Sequence] Two-Step Leave Approval` |

All 6 grouped approver resolvers and all 10 prime approval lifecycle activities are exercised across these 3 read-only example workflows.

---

## 4. Notes for Phase 5 Executor

1. **Zero Contract / Bridge Mutations Required**: No changes were needed to `Villsource.BuzMag.Approval.Contracts` or `IApprovalRuntimeBridge` — every Phase 1 and Phase 3 signature wired directly into Elsa 3.11.3.
2. **Project Purity Verified**: `Villsource.BuzMag.Approval.Workflows.csproj` references only `Villsource.BuzMag.Elsa.Core`, `Villsource.BuzMag.Approval.Contracts`, and the centrally pinned `Elsa.Scheduling` package (required for `Delay.FromHours(48)` in `PurchaseApprovalStateMachineWorkflow`). It has zero reference to `Villsource.BuzMag.Approval` (runtime) or EF Core.
3. **Stimulus Parsing Resilience**: `ApprovalActivityJsonHelper.GetResumeStimulus` reads `ApprovalWorkflowInputKeys.ResumeStimulus` (`"__approvalResumeStimulus"`) via `WorkflowJsonHelper.Parse<ApprovalResumeStimulus>`, supporting both direct in-process `ApprovalResumeStimulus` instances and serialized JSON representations across Elsa resume boundaries.
4. **Escalation Fallback Behavior**: `EscalateReview` resolves `OrgUnitApproverScope.SubjectOrgUnit` for `ApprovalSubjectKind.Anchor` when `FallbackApprovers` is left unset in Elsa Studio before invoking `IApprovalRuntimeBridge.EscalateActiveStageAsync`.
5. **Ready for Phase 5**: Proceed directly to implementing the Approval CQRS queries/commands, FluentValidation validators, and minimal API endpoints under `src/VillsourceModules/Approval/Villsource.BuzMag.Approval` backed by `ApprovalDbContext` and `IApprovalDecisionService`.

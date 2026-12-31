# Phase 4 of 6 — Prime Elsa Activities, Grouped Approver Nodes & Read-Only C# Example Workflows

> **Execution Session Guide**
> - **Recommended Model & Effort**: **Gemini Neon (`High` effort)** *(Max-Token-Savings Alternative: `Gemini Helium (XHigh)`)*
> - **Why**: Phase 4 integrates with Elsa 3.11.3's activity descriptor system, bookmark creation/resume callbacks, dynamic flowchart ports, and `StateMachine` + `Flowchart` + `Sequence` execution semantics. **Neon (`High`)** (or **Helium (`XHigh`)**) ensures every Elsa 3.11 API call and read-only `WorkflowBase` compiles cleanly on the first pass.
> - **Prior Phase Handoff Inputs**: **Read `docs/plans/approval/handoffs/phase-1-output.md` AND `docs/plans/approval/handoffs/phase-3-output.md` FIRST** to verify exact `IApproverResolverService`, `IApprovalRuntimeBridge`, and `ApprovalResumeStimulus` contracts.
> - **Required Handoff Output**: Must write `docs/plans/approval/handoffs/phase-4-output.md` before finishing.
> - **Testing Policy**: **Do NOT create any test projects or write unit/integration tests.** Verify strictly via `dotnet build src/Villsource.BuzMag.slnx`.

---

## 1. System & Architecture Overview (Read First)

You are implementing **Phase 4 of 6** of the **Approval Module** (`src/VillsourceModules/Approval`) in the **Villsource BuzMag** modular monolith (.NET 10, EF Core 10, PostgreSQL, Finbuckle Multitenancy, Mediator 3.x, Elsa 3.11.3, FullStackHero architecture).

### 1.1 Compiler-Enforced Thin Activities (`Villsource.BuzMag.Approval.Workflows`)
- Following the exact pattern in `src/VillsourceModules/People/Villsource.BuzMag.People.Workflows` and `src/VillsourceModules/Organization/Villsource.BuzMag.Organization.Workflows`, **`Villsource.BuzMag.Approval.Workflows.csproj` references ONLY `Villsource.BuzMag.Elsa.Core` and `Villsource.BuzMag.Approval.Contracts`**.
- It **never** references `Villsource.BuzMag.Approval` (runtime) or `ApprovalDbContext`. Every activity resolves `IApprovalRuntimeBridge` or `IApproverResolverService` from `context.GetRequiredService<T>()` and contains zero domain or persistence logic.
- All activities use **short, clear prime names** (like Elsa's built-in `If`, `Switch`, `Fork`, `Delay`, `Finish` — **no `*Activity` suffix** on class names!).
- All activities are designed to work across **all three Elsa 3.11 workflow kinds**:
  1. **`StateMachine`** (`Elsa.Workflows.Activities.StateMachine.Activities.StateMachine` — *Highlighted*)
  2. **`Flowchart`** (`Elsa.Workflows.Activities.Flowchart.Activities.Flowchart`)
  3. **`Sequence`** (`Elsa.Workflows.Activities.Sequence`)

### 1.2 Non-Negotiable FSH Golden Rules
1. **Do NOT modify `src/BuildingBlocks`**.
2. **TreatWarningsAsErrors is ON**: File-scoped namespaces, `ArgumentNullException.ThrowIfNull(context)`, `.ConfigureAwait(false)` on every `await`, propagate `context.CancellationToken`.
3. **No Tests Right Now**.

---

## 2. Phase 4 Scope & Guardrails

### In Scope
1. Read `phase-1-output.md` and `phase-3-output.md`.
2. Inspect `src/VillsourceModules/People/Villsource.BuzMag.People.Workflows/Extension.cs`, `src/VillsourceModules/Elsa/Villsource.BuzMag.Elsa.Core/Activities/Base/ConditionActivityBase.cs`, and `src/VillsourceModules/Elsa/Villsource.BuzMag.Elsa/ElsaConfigExtension.cs` to match exact Elsa 3.11.3 helper conventions in this repo.
3. Create `src/VillsourceModules/Approval/Villsource.BuzMag.Approval.Workflows/Villsource.BuzMag.Approval.Workflows.csproj` and add it to `src/Villsource.BuzMag.slnx`.
4. Implement the **6 Grouped Approver Resolver Activities** (so Elsa Studio's inspector panel stays minimal and focused per group!).
5. Implement the **10 Prime Approval Lifecycle Activities** + Studio UI property handlers (`IPropertyUIHandler`) + Elsa workflow termination safety-net handler.
6. Implement the **3 Read-Only C# Example Workflows** (`builder.AsReadonly()`) covering every prime activity across **State Machine (highlighted)**, **Flowchart**, and **Sequence**.
7. Register `elsa.AddApprovalWorkflowsModule()` in `Villsource.BuzMag.Elsa` (`Villsource.BuzMag.Elsa.csproj` + `ElsaConfigExtension.cs`).

### Out of Scope (Do NOT Touch in Phase 4)
- Do **not** implement HTTP endpoints in `Villsource.BuzMag.Approval` (Phase 5).
- Do **not** modify `Leave`, `Notifications`, or legacy `Workflows` (Phase 6).

---

## 3. Detailed Step-by-Step Implementation Instructions

### Step 4.1 — Create `Villsource.BuzMag.Approval.Workflows.csproj`

Create `src/VillsourceModules/Approval/Villsource.BuzMag.Approval.Workflows/Villsource.BuzMag.Approval.Workflows.csproj`:

```xml
<Project Sdk="Microsoft.NET.Sdk">

  <PropertyGroup>
    <TargetFramework>net10.0</TargetFramework>
    <ImplicitUsings>enable</ImplicitUsings>
    <Nullable>enable</Nullable>
    <RootNamespace>Villsource.BuzMag.Approval.Workflows</RootNamespace>
    <AssemblyName>Villsource.BuzMag.Approval.Workflows</AssemblyName>
  </PropertyGroup>

  <ItemGroup>
    <ProjectReference Include="..\..\Elsa\Villsource.BuzMag.Elsa.Core\Villsource.BuzMag.Elsa.Core.csproj" />
    <ProjectReference Include="..\Villsource.BuzMag.Approval.Contracts\Villsource.BuzMag.Approval.Contracts.csproj" />
  </ItemGroup>

</Project>
```

Add `Villsource.BuzMag.Approval.Workflows.csproj` to `src/Villsource.BuzMag.slnx` under `/VillsourceModules/Approval/`.
Create `ApprovalWorkflowMarker.cs` and `Constants/ApprovalActivityConstants.cs` (`Category = "Approval"`, `ApproversCategory = "Approval · Approvers"`).

---

### Step 4.2 — Implement the 6 Grouped Approver Resolver Activities (`Activities/Approvers/`)

To keep Elsa Studio's right-hand configuration panel clean for tenant admins, create an abstract base `ApproverResolutionBase : CodeActivity<IReadOnlyList<ApproverTargetDto>>` with:
- Optional input `Input<IReadOnlyList<ApproverTargetDto>?> MergeWith { get; set; } = default!;` (DisplayName: `"Merge With (Optional)"`, Order: 99 — allows chaining multiple resolver groups into a single deduplicated list for `ParallelReview` without needing an extra Merge node!)
- Output `Output<bool> Found { get; set; } = default!;`
- Helper `SetApproversResult(ActivityExecutionContext context, IApproverResolverService resolver, IReadOnlyList<ApproverTargetDto> resolved)` that calls `resolver.MergeAndDeduplicate(MergeWith.GetOrDefault(context), resolved)`, sets `context.SetResult(merged)`, and sets `Found.Set(context, merged.Count > 0)`.

Implement the **6 grouped prime resolver activities** (`[Activity(Namespace = "Villsource.BuzMag.Approval", Category = ApprovalActivityConstants.ApproversCategory, Version = 1, ...)]`):

1. **`DirectApprover`** (DisplayName: `"Direct Approver"`)
   - Inputs: `Kind` (`DirectApproverKind`: `User` | `Person` | `Position`, dropdown), `TargetIds` (`IReadOnlyList<string>`), `IncludeActing` (`bool = true`).
   - Calls `resolver.ResolveDirectAsync(...)`.
2. **`DocumentApprover`** (DisplayName: `"Document Actor Approver"`)
   - Inputs: `Role` (`ApprovalSubjectKind`: `Anchor` | `Initiator`, dropdown). *(Only 1 primary input!)*
   - Calls `resolver.ResolveDocumentActorAsync(context.WorkflowExecutionContext.Id, role, ct)`.
3. **`ManagerApprover`** (DisplayName: `"Manager Approver"`)
   - Inputs: `Kind` (`ManagerApproverKind`: `EffectiveManager` | `DirectManager` | `DottedLineManager`), `Subject` (`ApprovalSubjectKind = Anchor`), `FallbackToOrgUnit` (`bool = true`), `IncludeDelegates` (`bool = true`).
   - Calls `resolver.ResolveManagerAsync(...)`.
4. **`OrgUnitApprover`** (DisplayName: `"Org Unit Approver"`)
   - Inputs: `Scope` (`OrgUnitApproverScope`: `SubjectOrgUnit` | `AncestorOrgUnit` | `SpecificOrgUnit`), `Subject` (`ApprovalSubjectKind = Anchor`), `OrgUnitRefId` (`string?`), `AncestorLevel` (`int = 1`), `IncludeDelegates` (`bool = true`).
   - Calls `resolver.ResolveOrgUnitAsync(...)`.
5. **`ReportingChainApprover`** (DisplayName: `"Reporting Line Approver"`)
   - Inputs: `Mode` (`ReportingChainMode`: `AnyInReportingLine` | `MinJobGrade`), `Subject` (`ApprovalSubjectKind = Anchor`), `MinRankOrder` (`int?`), `MinLevelCategory` (`string?`), `MaxDepth` (`int = 10`), `IncludeDelegates` (`bool = true`).
   - Calls `resolver.ResolveReportingChainAsync(...)`.
6. **`AuthorityLimitApprover`** (DisplayName: `"Authority Limit Approver"`)
   - Inputs: `Amount` (`decimal`), `Currency` (`string = "THB"`), `Subject` (`ApprovalSubjectKind = Anchor`), `IncludeDelegates` (`bool = true`).
   - Calls `resolver.ResolveByAuthorityLimitAsync(...)`.

---

### Step 4.3 — Implement the 10 Prime Approval Activities (`Activities/`)

All activities live under `Category = "Approval"` with **no `*Activity` suffix**:

1. **`ReadPayload`** (`CodeActivity<object?>`, DisplayName: `"Read Payload"`):
   - Inputs: `Path` (`string`, e.g., `"totalAmount"`, `"leave.totalUnits"`), `ValueType` (`PayloadValueType = String`), `DefaultValue` (`object?`).
   - Output: `Found` (`Output<bool>`), plus `Result` (`Output<object?>`).
   - Calls `bridge.ReadPayloadFieldAsync(instanceId, path, valueType, defaultValue, ct)`.

2. **`AwaitReview`** (`Activity<string>`, DisplayName: `"Await Review"` — **Universal Sequential / Single-Decision Step**):
   - Works in **`Sequence`**, **`Flowchart`**, AND **`StateMachine`**:
   - Inputs:
     - `StageName` (`Input<string>`)
     - `Instructions` (`Input<string?>`)
     - `Mode` (`Input<ApprovalStageMode>`, default `Single`; allows `FirstResponder` when `Approvers` contains a pool like `AnyInReportingLine` or `Position`)
     - `Approvers` (`Input<IReadOnlyList<ApproverTargetDto>?>` — optional; defaults to `EffectiveManager` of `Anchor` inside `bridge.OpenStageAsync` when left unset!)
     - `Actions` (`Input<IReadOnlyList<string>>`, default `["Approve", "Reject", "Return"]`)
     - `ActionMetadata` (`Input<string?>`, `UIHint = InputUIHints.JsonEditor`, default `"{}"`)
     - `AllowWithdrawal` (`Input<bool>`, default `true`)
     - `DueHours` (`Input<int?>`)
   - Outputs:
     - `Result` (inherited `Output<string>?` — receives winning decision action string!)
     - `ActorUserId` (`Output<string?>`)
     - `ActorPersonRefId` (`Output<string?>`)
     - `Comment` (`Output<string?>`)
     - `ActionInput` (`Output<JsonObject?>` — parsed from `stimulus.ActionInputJson` so workflow steps can inspect user form data!)
   - Flowchart Outcomes: `[FlowNode("Approve", "Reject", "Return", "NoApprover", "Done")]` (and support custom action outcome names via `CompleteActivityWithOutcomesAsync(outcome, "Done")` — note: passing **both** `outcome` and `"Done"` ensures Flowchart nodes wired to `[Approve]`/`[Reject]`/`[<Custom>]` OR wired to `[Done]` -> `FlowSwitch`, AND `Sequence` / `StateMachine` containers all advance cleanly!).
   - Execution (`ExecuteAsync`):
     - Create bookmark first or generate bookmark ID: in Elsa 3.11, `var bookmark = context.CreateBookmark(new CreateBookmarkArgs { Callback = OnResumeAsync, AutoBurn = true });` gives `bookmark.Id`!
     - Call `var stageResult = await bridge.OpenStageAsync(new OpenApprovalStageRequest(..., BookmarkId: bookmark.Id), ct).ConfigureAwait(false);`.
     - If `!stageResult.HasApprovers`: remove/clear the unused bookmark (`context.ClearBookmarks()`), set `Result` to `"NoApprover"`, and `await context.CompleteActivityWithOutcomesAsync("NoApprover", "Done").ConfigureAwait(false);`.
   - Resume (`OnResumeAsync`):
     - Read `ApprovalResumeStimulus` from `context.GetWorkflowInput<ApprovalResumeStimulus>(ApprovalWorkflowInputKeys.ResumeStimulus)`.
     - Set `Result` (`context.SetResult(stimulus.OutcomeAction)`), `ActorUserId`, `ActorPersonRefId`, `Comment`, and `ActionInput`.
     - Call `await context.CompleteActivityWithOutcomesAsync(stimulus.OutcomeAction, "Done").ConfigureAwait(false);`.

3. **`ParallelReview`** (`Activity<string>`, DisplayName: `"Parallel Review"` — **Concurrent Multi-Reviewer Step Without Queue Waiting**):
   - Specifically designed for Project Documents / Committee reviews where 2+ reviewers all see, comment, and submit actions **at the same time** without waiting in a queue!
   - Inputs:
     - `StageName` (`Input<string>`)
     - `Instructions` (`Input<string?>`)
     - `Approvers` (`Input<IReadOnlyList<ApproverTargetDto>>`)
     - `Rule` (`Input<ApprovalStageMode>`, default `ApprovalStageMode.ParallelAll`; options: `ParallelAll`, `ParallelQuorum`, `ParallelPercent`, `ParallelCollectAll`)
     - `Threshold` (`Input<decimal>`, default `1` — count for `ParallelQuorum`, percentage for `ParallelPercent`)
     - `ShortCircuitActions` (`Input<IReadOnlyList<string>>`, default `["Reject", "Return"]`; set `[]` to wait so all reviewers can submit feedback/comments first!)
     - `Actions` (`Input<IReadOnlyList<string>>`, default `["Approve", "Reject", "Return"]`)
     - `ActionMetadata` (`Input<string?>`, `UIHint = InputUIHints.JsonEditor`, default `"{}"`)
     - `AllowWithdrawal` (`Input<bool>`, default `true`)
     - `DueHours` (`Input<int?>`)
   - Outputs:
     - `Result` (`string` winning outcome)
     - `ApprovedCount` (`Output<int>`)
     - `RejectedCount` (`Output<int>`)
     - `Reviews` (`Output<JsonArray?>` — array of all reviewers' decisions, comments, and custom inputs)
   - Flowchart Outcomes: `[FlowNode("Approve", "Reject", "Return", "NoApprover", "Done")]`
   - Execution & Resume: Same thin `CreateBookmark` → `bridge.OpenStageAsync` → `OnResumeAsync` pattern as `AwaitReview`!

4. **`OpenReview`** (`CodeActivity<string>`, DisplayName: `"Open Review"` — **Non-Blocking Stage Opener for `StateMachine` `State.Entry`**):
   - Inputs: `StageName`, `Instructions`, `Mode` (`ApprovalStageMode = Single`), `Threshold` (`int = 1`), `Approvers` (`IReadOnlyList<ApproverTargetDto>?`), `AllowWithdrawal` (`bool = true`), `DueHours` (`int?`).
   - Calls `bridge.OpenStageAsync(...)` with `BookmarkId: null` and sets `Result` to `StageRefId` (completes immediately so `StateMachine` proceeds to schedule outbound `WaitAction` and `Delay` transition triggers!).

5. **`WaitAction`** (`Activity<JsonObject?>`, DisplayName: `"Wait Action"` — **`StateMachine` Transition Trigger**):
   - Inputs: `Action` (`Input<string>`, default `"Approve"`), `ActionMetadata` (`Input<string?>`, `UIHint = InputUIHints.JsonEditor`, default `"{}"`).
   - Outputs: `Result` (`JsonObject?` action input), `ActorUserId` (`Output<string?>`), `Comment` (`Output<string?>`).
   - `ExecuteAsync`: Creates bookmark (`Callback = OnResumeAsync, AutoBurn = true`), calls `await bridge.BindStageActionTriggerAsync(new BindStageActionTriggerRequest(instanceId, action, metadata, bookmark.Id), ct).ConfigureAwait(false);`.
   - `OnResumeAsync`: Reads `ApprovalResumeStimulus`, sets outputs, calls `await context.CompleteActivityAsync().ConfigureAwait(false);` (which triggers the `StateMachine` `Transition`!).

6. **`SetStatus`** (`CodeActivity`, DisplayName: `"Set Status"`):
   - Inputs: `Status` (`Input<string>`), `StageName` (`Input<string?>`), `NotifySource` (`Input<bool> = true`).
   - Calls `bridge.SetDocumentStatusAsync(...)`.

7. **`EscalateReview`** (`CodeActivity<bool>`, DisplayName: `"Escalate Review"`):
   - Inputs: `FallbackApprovers` (`Input<IReadOnlyList<ApproverTargetDto>?>` — defaults to `OrgUnitManager` of `Anchor` if unset), `Reason` (`Input<string> = "Review SLA exceeded."`).
   - Calls `bridge.EscalateActiveStageAsync(...)`.

8. **`RecordLog`** (`CodeActivity`, DisplayName: `"Record Log"`):
   - Inputs: `Action` (`Input<string>`), `Note` (`Input<string>`), `DataJson` (`Input<string?>`).
   - Calls `bridge.AppendSystemLogAsync(...)`.

9. **`SendNotice`** (`CodeActivity`, DisplayName: `"Send Notice"`):
   - Inputs: `To` (`Input<NoticeRecipientKind> = Both`), `CustomUserIds` (`Input<IReadOnlyList<string>?>`), `Title` (`Input<string>`), `Message` (`Input<string>`).
   - Calls `bridge.SendNoticeAsync(...)`.

10. **`CompleteApproval`** (`CodeActivity`, DisplayName: `"Complete Approval"`):
    - Inputs: `Outcome` (`Input<string> = "Approved"`), `Comment` (`Input<string?>`), `ResultPayloadJson` (`Input<string?>`, `UIHint = InputUIHints.JsonEditor`).
    - Calls `bridge.CompleteDocumentAsync(...)`.

---

### Step 4.4 — Implement Elsa Termination Safety-Net Listener (`Handlers/ElsaWorkflowTerminationSafetyNetHandler.cs`)

Inspect Elsa 3.11's `Elsa.Workflows.Runtime.Notifications.WorkflowInstanceSaved` or `Elsa.Workflows.Notifications.WorkflowFinished` (`Elsa.Mediator.Contracts.INotificationHandler<T>`).
When a workflow finishes in `WorkflowSubStatus.Faulted` or `WorkflowSubStatus.Cancelled`, resolve a scoped `IApprovalRuntimeBridge` and call `HandleEngineTerminationSafetyNetAsync(workflowInstanceId, isFaulted, isCancelled, reason, ct)` (which is a no-op if `ApprovalDocument` is already terminal or if `workflowInstanceId` does not belong to `Approval`).

---

### Step 4.5 — Implement the 3 Read-Only C# Example Workflows (`Examples/`)

Every example inherits `Elsa.Workflows.WorkflowBase` and calls `builder.AsReadonly();` so tenant admins can view them in Elsa Studio as read-only reference templates!

1. **🌟 [HIGHLIGHTED] `Examples/PurchaseApprovalStateMachineWorkflow.cs` (`StateMachine` kind)**:
   - `DefinitionId`: `"example-approval-statemachine"`
   - `Name`: `"[Example · State Machine] Purchase Approval with Escalation & Parallel Committee"`
   - Exercises: `StateMachine`, `StateMachineState`, `Transition`, `ReadPayload`, `RecordLog` (auto-approve `totalAmount <= 1000`), `SetStatus`, `ManagerApprover` + `OpenReview`, `WaitAction("Approve")`, `WaitAction("AskClarification")` (custom UI button metadata JSON with dynamic `"topic"` field!), `DocumentApprover` (`Clarification` state looping back to `ManagerReview`), competing `Delay(48h)` + `OrgUnitApprover` + `EscalateReview` transition, `DirectApprover` (`Position`) + `OrgUnitApprover` (`MergeWith`) + `ParallelReview` (`FinanceCommittee` state), `SendNotice`, and `CompleteApproval`!
2. **`Examples/ProjectDocumentFlowchartWorkflow.cs` (`Flowchart` kind)**:
   - `DefinitionId`: `"example-approval-flowchart"`
   - `Name`: `"[Example · Flowchart] Project Document Parallel Peer Review"`
   - Exercises: `Flowchart`, `DirectApprover` (`Position`: `["POS-TECH-LEAD", "POS-SEC-LEAD"]`) chained via `MergeWith` into `OrgUnitApprover`, feeding **`ParallelReview`** (`Rule = ParallelQuorum`, `Threshold = 2`, `ShortCircuitActions = []` so all reviewers can comment and review concurrently without waiting in a queue!), dynamic outcome `Connection`s (`Approve`, `Return`, `Reject`) into `CompleteApproval`.
3. **`Examples/LeaveApprovalSequenceWorkflow.cs` (`Sequence` kind)**:
   - `DefinitionId`: `"example-approval-sequence"`
   - `Name`: `"[Example · Sequence] Two-Step Leave Approval"`
   - Exercises: `Sequence`, `ReadPayload` (`"leave.totalUnits"`), `ManagerApprover` → `AwaitReview` (Step 1), `If` (`decision == "Approve" && days > 5`) → `SetStatus` + `OrgUnitApprover` (`SpecificOrgUnit = "OU-HR"`) → `AwaitReview` (Step 2) + `ReportingChainApprover` / `AuthorityLimitApprover` showcase or clean 2-step completion → `CompleteApproval`. *(Ensure all 6 grouped approver activities and all 10 lifecycle activities appear across the 3 examples!)*

---

### Step 4.6 — Register Module Extension in `Villsource.BuzMag.Elsa`

1. Create `Extension.cs` in `Villsource.BuzMag.Approval.Workflows`:
   ```csharp
   public static class Extension
   {
       public static IModule AddApprovalWorkflowsModule(this IModule elsa)
       {
           ArgumentNullException.ThrowIfNull(elsa);

           elsa.AddVariableTypeAndAlias<ApproverTargetDto>(nameof(ApproverTargetDto), ApprovalActivityConstants.Category);
           elsa.Services.AddNotificationHandlersFrom<ApprovalWorkflowMarker>();
           elsa.AddActivitiesFrom<ApprovalWorkflowMarker>();
           elsa.AddWorkflowsFrom<ApprovalWorkflowMarker>();

           return elsa;
       }
   }
   ```
2. Add `<ProjectReference Include="..\..\Approval\Villsource.BuzMag.Approval.Workflows\Villsource.BuzMag.Approval.Workflows.csproj" />` to `src/VillsourceModules/Elsa/Villsource.BuzMag.Elsa/Villsource.BuzMag.Elsa.csproj`.
3. Call `elsa.AddApprovalWorkflowsModule();` in `src/VillsourceModules/Elsa/Villsource.BuzMag.Elsa/ElsaConfigExtension.cs` right next to `elsa.AddPeopleWorkflowsModule();`.

---

## 4. Verification Commands (Must Pass with 0 Warnings, 0 Errors)

```powershell
dotnet build src/VillsourceModules/Approval/Villsource.BuzMag.Approval.Workflows/Villsource.BuzMag.Approval.Workflows.csproj
dotnet build src/VillsourceModules/Elsa/Villsource.BuzMag.Elsa/Villsource.BuzMag.Elsa.csproj
dotnet build src/Villsource.BuzMag.slnx
```

---

## 5. Mandatory Handoff Output File (`docs/plans/approval/handoffs/phase-4-output.md`)

Before ending your session, create `docs/plans/approval/handoffs/phase-4-output.md` containing:
1. **Build Status**: Confirmation of `0 Warning(s), 0 Error(s)` on `src/Villsource.BuzMag.slnx`.
2. **Created / Modified Files List**.
3. **Catalog of Registered Elsa Activities & Example Workflow Definition IDs**:
   - Exact class names, Studio display names, and categories of all 16 activities (6 grouped approver resolvers + 10 prime approval activities).
   - Exact `DefinitionId`s of the 3 read-only example workflows.
4. **Notes for Phase 5 Executor**: Any updates made to `Approval.Contracts` DTOs or `IApprovalRuntimeBridge` if needed during Elsa wiring.

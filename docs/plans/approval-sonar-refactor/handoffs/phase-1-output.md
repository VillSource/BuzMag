# Phase 1 Handoff Output — Workflows, EF Configuration & Minimal API Endpoints

> **Status**: Complete  
> **Target Errors Fixed**: 6 / 6 (`S138`)  
> **Remaining Errors in `src/VillsourceModules/Approval`**: **54** (`Approval.Workflows`: **0**, `Approval`: **54**)

---

## 1. Files Modified / Added

### Modified Files
1. `src/VillsourceModules/Approval/Villsource.BuzMag.Approval.Workflows/Examples/LeaveApprovalSequenceWorkflow.cs`
   - Extracted from `Build(IWorkflowBuilder)`:
     - `private static ManagerApprover CreateManagerReviewResolver(Variable<IReadOnlyList<ApproverTargetDto>> managerApprovers)`
     - `private static AwaitReview CreateManagerReviewAwait(Variable<IReadOnlyList<ApproverTargetDto>> managerApprovers, Variable<string> decision)`
     - `private static If CreateExtendedLeaveIf(Variable<object?> leaveDays, Variable<IReadOnlyList<ApproverTargetDto>> secondStepApprovers, Variable<string> decision)`
2. `src/VillsourceModules/Approval/Villsource.BuzMag.Approval.Workflows/Examples/ProjectDocumentFlowchartWorkflow.cs`
   - Extracted from `Build(IWorkflowBuilder)`:
     - `private static Flowchart BuildFlowchart(Variable<IReadOnlyList<ApproverTargetDto>> reviewers, Variable<string> peerDecision)`
     - `private static DirectApprover CreateResolveLeadPositions(Variable<IReadOnlyList<ApproverTargetDto>> reviewers)`
     - `private static OrgUnitApprover CreateMergeOrgUnitLeader(Variable<IReadOnlyList<ApproverTargetDto>> reviewers)`
     - `private static ParallelReview CreateParallelPeerReview(Variable<IReadOnlyList<ApproverTargetDto>> reviewers, Variable<string> peerDecision)`
     - `private static CompleteApproval CreateCompleteApproval(string outcome, string comment)`
3. `src/VillsourceModules/Approval/Villsource.BuzMag.Approval.Workflows/Examples/PurchaseApprovalStateMachineWorkflow.cs`
   - Converted class declaration to `public sealed partial class PurchaseApprovalStateMachineWorkflow : WorkflowBase`.
   - `Build(IWorkflowBuilder)` now delegates state/transition construction to `BuildStates(...)` and `BuildTransitions(...)` in the new partial file.
4. `src/VillsourceModules/Approval/Villsource.BuzMag.Approval.Workflows/Workflows/SimpleApprovalStateMachineWorkflow.cs`
   - Extracted from `Build(IWorkflowBuilder)`:
     - `private static List<StateMachineState> BuildStates(Variable<IReadOnlyList<ApproverTargetDto>> managerApprovers)`
     - `private static StateMachineState BuildEvaluateState(Variable<IReadOnlyList<ApproverTargetDto>> managerApprovers)`
     - `private static StateMachineState BuildEffectiveManagerReviewState(Variable<IReadOnlyList<ApproverTargetDto>> managerApprovers)`
     - `private static StateMachineState BuildTerminalState(string name, string noticeTitle, string noticeMessage, string outcome)`
     - `private static List<Transition> BuildTransitions(Variable<IReadOnlyList<ApproverTargetDto>> managerApprovers)`
5. `src/VillsourceModules/Approval/Villsource.BuzMag.Approval/Data/Configurations/ApprovalDocumentConfiguration.cs`
   - Extracted from `Configure(EntityTypeBuilder<ApprovalDocument>)`:
     - `private static void ConfigureTableAndKeys(EntityTypeBuilder<ApprovalDocument> builder)`
     - `private static void ConfigureScalarProperties(EntityTypeBuilder<ApprovalDocument> builder)`
     - `private static void ConfigureIndexes(EntityTypeBuilder<ApprovalDocument> builder)`
     - `private static void ConfigureNavigations(EntityTypeBuilder<ApprovalDocument> builder)`
6. `src/VillsourceModules/Approval/Villsource.BuzMag.Approval/Features/v1/Endpoints/ApprovalEndpoints.cs`
   - Extracted from `MapApprovalEndpoints(this IEndpointRouteBuilder)`:
     - `private static void MapDocumentReadEndpoints(RouteGroupBuilder group)`
     - `private static void MapInboxEndpoints(RouteGroupBuilder group)`
     - `private static void MapDocumentActionEndpoints(RouteGroupBuilder group)`
     - `private static void MapSubmitApprovalActionEndpoint(RouteGroupBuilder group)`
     - `private static void MapDocumentDetailEndpoint(RouteGroupBuilder group)`
   - Preserved exact route registration order: literal `/documents/*` before `/documents/{documentRefId}`, and literal `/inbox/*` before `/inbox`.

### Added Files
1. `src/VillsourceModules/Approval/Villsource.BuzMag.Approval.Workflows/Examples/PurchaseApprovalStateMachineWorkflow.States.cs`
   - Partial class containing state and transition builders to keep both files well under the `S104` 500-LOC limit:
     - `BuildStates(...)`
     - `BuildEvaluateState(...)`
     - `BuildAutoApprovedState()`
     - `BuildManagerReviewState(...)`
     - `BuildClarificationState(...)`
     - `BuildFinanceCommitteeState(...)`
     - `BuildTerminalState(...)`
     - `BuildTransitions(...)`
     - `BuildManagerTransitions(...)`
     - `BuildCommitteeTransitions(...)`
     - `BuildEscalationTransition(...)`

---

## 2. Verification Results

### `Villsource.BuzMag.Approval.Workflows`
Command:
```powershell
dotnet build src/VillsourceModules/Approval/Villsource.BuzMag.Approval.Workflows/Villsource.BuzMag.Approval.Workflows.csproj --no-restore
```
Result:
- **Build succeeded**
- **0 Warning(s)**
- **0 Error(s)**

### `Villsource.BuzMag.Approval`
Command:
```powershell
$output = dotnet build src/VillsourceModules/Approval/Villsource.BuzMag.Approval/Villsource.BuzMag.Approval.csproj --no-restore 2>&1
```
Result:
- **0 Warning(s)**
- **54 Error(s)** (down from baseline 56 in `Approval`, 60 total across the module)
- **0 errors** in `ApprovalDocumentConfiguration.cs`
- **0 errors** in `ApprovalEndpoints.cs`

---

## 3. Notes for Phase 2
- No rule suppressions, `.editorconfig`, or `SonarLint.xml` changes were made.
- No files in `Features/v1/Queries/`, `Domain/`, or `Services/` were touched.
- No `src/BuildingBlocks` files were touched.
- All EF Core table names, column configs, indexes, filters, and navigations are identical.
- All Elsa activity IDs, names, variable names, outcomes, and transitions are identical.

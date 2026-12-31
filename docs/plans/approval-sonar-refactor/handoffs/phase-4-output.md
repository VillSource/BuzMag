# Phase 4 Handoff Output — Core Approval Services (`ApprovalService`, `ApprovalRuntimeBridge`, `ApproverResolverService`)

> **Status**: Complete  
> **Target Errors Fixed**: 18 / 18 (`S104`, `S138`, `S1541`, `S3776`)  
> **Remaining Errors in `src/VillsourceModules/Approval`**: **12** (`Approval.Contracts`: **0**, `Approval.Workflows`: **0**, `Approval`: **12** — all in `ApprovalDecisionService.cs`)

---

## 1. Files Modified / Added

### Modified Files
1. `src/VillsourceModules/Approval/Villsource.BuzMag.Approval/Services/ApprovalService.cs` (133 lines)
   - Retains the primary constructor and the three public `IApprovalService` entrypoints (`SubmitAsync`, `CancelBySourceAsync`, `GetBySourceAsync`).
   - `SubmitAsync` now executes the crisp 4-stage sequential pipeline: `ValidateSubmitRequest` → `WarnIfUnregisteredDocumentType` → `ResolveSubmitActorsAsync` → `TryReserveNextAttemptAsync` → `PersistAndDispatchAsync`.
   - `CancelBySourceAsync` uses shared `QueryBySource`, `ResolveCancelActorAsync`, and `TryCancelWorkflowInstanceAsync`.
   - `GetBySourceAsync` reuses `QueryBySource`.
2. `src/VillsourceModules/Approval/Villsource.BuzMag.Approval/Services/ApprovalRuntimeBridge.cs` (412 lines)
   - Retains the primary constructor and all 10 public `IApprovalRuntimeBridge` entrypoints (`GetExecutionContextAsync`, `ReadPayloadFieldAsync`, `OpenStageAsync`, `BindStageActionTriggerAsync`, `SetDocumentStatusAsync`, `EscalateActiveStageAsync`, `AppendSystemLogAsync`, `SendNoticeAsync`, `CompleteDocumentAsync`, `HandleEngineTerminationSafetyNetAsync`).
   - `OpenStageAsync` delegates to `LoadDocumentWithStagesAndReviewsAsync`, `ResolveStageApproversAsync`, `CancelPendingStagesAndReviews`, and `CreateAndAssignStage`.
   - `CompleteDocumentAsync` delegates actor/comment resolution to `ResolveFinalActorAndComment` and terminal status mapping to `MapOutcomeToTerminalStatus`.
   - `BindStageActionTriggerAsync`, `EscalateActiveStageAsync`, and `HandleEngineTerminationSafetyNetAsync` reuse `LoadDocumentWithStagesAndReviewsAsync` and `FindActivePendingStage`.
3. `src/VillsourceModules/Approval/Villsource.BuzMag.Approval/Services/ApproverResolverService.cs` (277 lines)
   - Retains the primary constructor and all 7 public `IApproverResolverService` entrypoints (`ResolveDirectAsync`, `ResolveDocumentActorAsync`, `ResolveManagerAsync`, `ResolveOrgUnitAsync`, `ResolveReportingChainAsync`, `ResolveByAuthorityLimitAsync`, `MergeAndDeduplicate`).
   - `ResolveDirectAsync` normalizes IDs via `NormalizeDistinctTargetIds` and dispatches by `DirectApproverKind` to `ResolveDirectUsersAsync`, `ResolveDirectPersonsAsync`, and `ResolveDirectPositionsAsync`.
   - `ResolveDocumentActorAsync` dispatches to `ResolveAnchorActorAsync` / `BuildInitiatorActorResult`.
   - `ResolveManagerAsync` dispatches to `ResolveEffectiveManagerAsync` / `ResolveLineManagerAsync`.
   - `ResolveOrgUnitAsync` dispatches to `ResolveSpecificOrgUnitAsync` / `ResolveSubjectOrgUnitAsync` / `ResolveAncestorOrgUnitAsync`.

### Added Partial Files
1. `src/VillsourceModules/Approval/Villsource.BuzMag.Approval/Services/ApprovalService.Helpers.cs` (414 lines)
   - `public sealed partial class ApprovalService` private helpers, records, and `[LoggerMessage]` declarations:
     - `ValidateSubmitRequest(SubmitApprovalRequest request)`
     - `IsSourceRefValid(ApprovalSourceRef? sourceRef)`
     - `NormalizeOptional(string? value)`
     - `WarnIfUnregisteredDocumentType(ValidatedSubmitInput input)`
     - `ResolveSubmitActorsAsync(ValidatedSubmitInput input, CancellationToken cancellationToken)`
     - `FallbackIfBlank(string? value, string fallback)`
     - `ComputeIsOnBehalf(string? initiatorPersonRefId, string anchorPersonRefId, string initiatorUserId, string? anchorUserId)`
     - `QueryBySource(string source, string documentType, string documentNo)`
     - `TryReserveNextAttemptAsync(ValidatedSubmitInput input, CancellationToken cancellationToken)`
     - `PersistAndDispatchAsync(ValidatedSubmitInput input, ResolvedSubmitActors actors, int attemptNo, CancellationToken cancellationToken)`
     - `TrySaveSubmittedDocumentAsync(ApprovalDocument document, ValidatedSubmitInput input, CancellationToken cancellationToken)`
     - `BuildCorrelationId(ValidatedSubmitInput input, int attemptNo)` (preserves existing `CA1308` suppression for lowercase correlation ID convention)
     - `BuildWorkflowInput(ApprovalDocument document, JsonDocument payload)`
     - `ResolveCancelActorAsync(string? actorUserId, CancellationToken cancellationToken)`
     - `TryCancelWorkflowInstanceAsync(string workflowInstanceId, string documentRefId, CancellationToken cancellationToken)`
     - `ResolveCurrentUserId()`, `ResolveInitiatorMetadataAsync(...)`, `MarkDispatchedDocumentFaultedAsync(...)`, `IsUniqueConstraintViolation(...)`
     - Private records: `ValidatedSubmitInput`, `ResolvedSubmitActors`
     - All 4 `[LoggerMessage]` partial methods preserved intact.
2. `src/VillsourceModules/Approval/Villsource.BuzMag.Approval/Services/ApprovalRuntimeBridge.Helpers.cs` (311 lines)
   - `public sealed partial class ApprovalRuntimeBridge` private helpers, lookup table, and `[LoggerMessage]` declarations:
     - `private static readonly FrozenDictionary<string, ApprovalDocumentStatus> OutcomeTerminalStatusMap` (case-insensitive lookup used by `MapOutcomeToTerminalStatus`, falling back to `ApprovalDocumentStatus.Approved`)
     - `LoadDocumentWithStagesAndReviewsAsync(string workflowInstanceId, CancellationToken cancellationToken)`
     - `FindActivePendingStage(ApprovalDocument document)`
     - `ResolveStageApproversAsync(OpenApprovalStageRequest request, CancellationToken cancellationToken)`
     - `CancelPendingStagesAndReviews(ApprovalDocument document, DateTimeOffset nowUtc)`
     - `CreateAndAssignStage(ApprovalDocument document, OpenApprovalStageRequest request, IReadOnlyList<ApproverTargetDto> approvers, DateTimeOffset nowUtc)`
     - `BuildAllowedActionsDocument(OpenApprovalStageRequest request)`
     - `BuildShortCircuitDocument(OpenApprovalStageRequest request)`
     - `ResolveFinalActorAndComment(ApprovalDocument document, string? requestedComment)`
     - `ResolveNoticeRecipientsAsync(...)`, `AddAnchorRecipientAsync(...)`, `AddInitiatorRecipient(...)`, `AddSpecificRecipients(...)`
     - `ComputeQuorumRequirements(...)`, `ComputePercentQuorum(...)`, `MapOutcomeToTerminalStatus(...)`, `TryParseJsonDocument(...)`
     - All 10 `[LoggerMessage]` partial methods preserved intact.
3. `src/VillsourceModules/Approval/Villsource.BuzMag.Approval/Services/ApproverResolverService.Strategies.cs` (362 lines)
   - `public sealed partial class ApproverResolverService` strategy sub-resolvers:
     - `NormalizeDistinctTargetIds(IReadOnlyCollection<string>? targetIds)`
     - `ResolveDirectUsersAsync(...)`, `ResolveDirectPersonsAsync(...)`, `ResolveDirectPositionsAsync(...)`, `AddNominalPositionWorkers(...)`
     - `ResolveAnchorActorAsync(...)`, `BuildInitiatorActorResult(...)`
     - `ResolveEffectiveManagerAsync(...)`, `ResolveLineManagerAsync(...)`
     - `ResolveSpecificOrgUnitAsync(...)`, `ResolveSubjectOrgUnitAsync(...)`, `ResolveAncestorOrgUnitAsync(...)`
4. `src/VillsourceModules/Approval/Villsource.BuzMag.Approval/Services/ApproverResolverService.Helpers.cs` (282 lines)
   - `public sealed partial class ApproverResolverService` shared context loaders, delegate/worker mapping, records, and `[LoggerMessage]` declarations:
     - `LoadDocumentActorSnapshotAsync(...)`, `LoadSubjectContextAsync(...)`, `LoadSubjectPrimarySeatAsync(...)`
     - `MapResolvedHumanApproverAsync(...)`, `ResolvePositionWithOptionalDelegatesAsync(...)`, `AddPositionDelegateWorkersAsync(...)`
     - `AddWorkerIfBound(...)`, `TryResolveChainAsync<T>(...)`
     - Private records: `DocumentActorSnapshot`, `SubjectContext`
     - All 6 `[LoggerMessage]` partial methods preserved intact.

---

## 2. Behavior Preservation Verification

- **All public service contracts & DI registrations unchanged**: `IApprovalService`, `IApprovalRuntimeBridge`, `IApproverResolverService`.
- **Duplicate-submission race & Elsa fault rollback preserved**: `ApprovalDocument` is still persisted with `PreferredInstanceId` before `DispatchLatestPublishedAsync`, unique-constraint violations detach the entity and return `ACTIVE_APPROVAL_EXISTS`, and failed dispatches call `MarkDispatchedDocumentFaultedAsync`.
- **Direct/Position vs. Position-with-delegates ordering preserved**: `ResolveDirectPositionsAsync` adds nominal workers first then delegates; `ResolvePositionWithOptionalDelegatesAsync` adds delegates first (when `includeDelegates` is true) then nominal workers, preserving exact `MergeAndDeduplicate` precedence.
- **OrgUnit `SpecificOrgUnit` null-context behavior preserved**: `LoadSubjectContextAsync` is still called to resolve `DocumentType`, and `SpecificOrgUnit` still proceeds even when `context` is null.
- **All `[LoggerMessage]` signatures, log levels, and templates preserved verbatim**.

---

## 3. Verification Results

### `Villsource.BuzMag.Approval`
Command:
```powershell
$out = dotnet build src/VillsourceModules/Approval/Villsource.BuzMag.Approval/Villsource.BuzMag.Approval.csproj --no-restore 2>&1
$phase4Hits = $out | Select-String "ApprovalService|ApprovalRuntimeBridge|ApproverResolverService"
$nonSonar = $out | Select-String ": (error|warning) (?!S\d+:)" | Select-Object -Unique
$sonar = $out | Select-String ": error S\d+:" | Select-Object -Unique
```

Result:
- Phase 4 target files (`ApprovalService*`, `ApprovalRuntimeBridge*`, `ApproverResolverService*`): **0 errors / 0 warnings**
- Non-Sonar errors/warnings across the project: **0**
- Unique remaining Sonar errors in `Villsource.BuzMag.Approval`: **12** (exact Phase 4 target — **all 12 inside `ApprovalDecisionService.cs`**):
  - Line 1: `S104` (666 LOC > 500)
  - Line 30 (`GetAvailableActionsAsync` / caller check): `S1541` (CC 14 > 10)
  - Line 90 (`SubmitActionAsync`): `S138` (164 LOC), `S1541` (CC 23), `S3776` (Cognitive 18)
  - Line 290: `S1541` (CC 14 > 10)
  - Line 436 (`FindCallerPendingReviewAsync`): `S138` (74 LOC), `S1541` (CC 17), `S3776` (Cognitive 19)
  - Line 537 (`EvaluateStageCompletion`): `S138` (97 LOC), `S1541` (CC 25), `S3776` (Cognitive 32)

### Sibling Projects
- `Villsource.BuzMag.Approval.Contracts`: **Build succeeded (0 Warning(s), 0 Error(s))**
- `Villsource.BuzMag.Approval.Workflows`: **Build succeeded (0 Warning(s), 0 Error(s))**

---

## 4. Notes for Phase 5
- No Sonar rule suppressions (`#pragma`, `[SuppressMessage]`), `.editorconfig`, or `SonarLint.xml` changes were made.
- `ApprovalDecisionService.cs` was not touched and is the sole remaining file with Sonar errors (12 errors → target 0 in Phase 5).
- No files in `src/BuildingBlocks` were touched.
- Note for Phase 5: remember that Sonar `S1541` counts conditional access (`?.`) and null-coalescing (`??`) operators toward cyclomatic complexity, and splitting `ApproverResolverService` into 3 focused partials kept every file comfortably under `S104` (≤ 415 LOC).
- No `git commit` was created; changes are ready for coordinator verification and commit.

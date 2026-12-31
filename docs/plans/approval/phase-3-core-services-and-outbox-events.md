# Phase 3 of 6 — Core Services, Grouped Approver Resolver, Parallel Quorum Engine & FSH Outbox Eventing

> **Execution Session Guide**
> - **Recommended Model & Effort**: **Gemini Neon (`High` effort)** *(Max-Token-Savings Alternative: `Gemini Helium (XHigh)`)*
> - **Why**: Phase 3 contains the highest business-logic density in the module: race-safe parallel vs. sequential quorum tallying, API caller permission & dynamic post-open delegation verification, 6-group organizational approver resolution across `People.Contracts` and `Organization.Contracts`, safe `JsonDocument` cloning/conversion for Elsa, and FSH `IOutboxStore` integration event publishing. **Neon (`High`)** provides frontier reasoning accuracy at much lower cost than Carbon.
> - **Prior Phase Handoff Inputs**: **Read `docs/plans/approval/handoffs/phase-1-output.md` AND `docs/plans/approval/handoffs/phase-2-output.md` FIRST** before writing code.
> - **Required Handoff Output**: Must write `docs/plans/approval/handoffs/phase-3-output.md` before finishing.
> - **Testing Policy**: **Do NOT create any test projects or write unit/integration tests.** Verify strictly via `dotnet build src/Villsource.BuzMag.slnx`.

---

## 1. System & Architecture Overview (Read First)

You are implementing **Phase 3 of 6** of the **Approval Module** (`src/VillsourceModules/Approval`) in the **Villsource BuzMag** modular monolith (.NET 10, EF Core 10, PostgreSQL, Finbuckle Multitenancy, Mediator 3.x, Elsa 3.11.3, FullStackHero architecture).

### 1.1 How Services Divide Responsibilities
All domain & persistence logic lives in injected services inside `Villsource.BuzMag.Approval` (never inside Elsa activities):
1. **`ApprovalService` (`IApprovalService`)** — Cross-module submission, cancellation, and source-traceback queries (`Source`, `DocumentType`, `DocumentNo`). Enriches `Anchor` & `Initiator` via `IPeopleDirectoryService`, safely converts `JsonDocument` payloads for Elsa inputs, and dispatches published workflows via `IWorkflowDispatchGateway`.
2. **`ApproverResolverService` (`IApproverResolverService`)** — Powers the 6 grouped tenant-admin approver resolution strategies (`Direct`, `DocumentActor`, `Manager`, `OrgUnit`, `ReportingChain`, `AuthorityLimit`) using `IPeopleDirectoryService` and `IChainOfCommandService`.
3. **`ApprovalRuntimeBridge` (`IApprovalRuntimeBridge`)** — Called by thin Elsa activities (Phase 4) to read payload paths, open sequential or parallel stages, bind `StateMachine` `WaitAction` triggers, update business status, escalate overdue stages, log auto-decisions, send FYI notices, and finalize outcomes.
4. **`ApprovalDecisionService` (`IApprovalDecisionService`, internal to `Approval`)** — Enforces **API caller permission** strictly from `ApprovalReview` (+ post-open dynamic delegation check), validates custom UI action metadata rules (`requiresComment`, required dynamic `fields`), supports non-queued **concurrent parallel reviews** (Project Document style) and **sequential multi-tier reviews** (PO/PR style), and resumes Elsa bookmarks via `IWorkflowDispatchGateway.ResumeBookmarkAsync` when stage rules are satisfied.
5. **`ApprovalIntegrationEventPublisher`** — Subscribes to aggregate `IDomainEvent`s (dispatched by FSH's `DomainEventsInterceptor`) and writes `IIntegrationEvent`s into **FSH's existing `IOutboxStore`** (`FSH.Framework.Eventing.Outbox`) — zero custom outbox tables or duplicate dispatchers!

### 1.2 Non-Negotiable FSH Golden Rules
1. **Use Existing FSH Outbox**: Inject `FSH.Framework.Eventing.Outbox.IOutboxStore` directly in `ApprovalIntegrationEventPublisher` (`await outboxStore.AddAsync(integrationEvent, cancellationToken).ConfigureAwait(false);`). Do **not** call `AddEventingForDbContext<ApprovalDbContext>()` (because `IdentityModule` already registers the global `IOutboxStore` polled by `OutboxDispatcherHostedService`), and do **not** modify `src/BuildingBlocks`.
2. **TreatWarningsAsErrors is ON**: `public sealed` handlers/services, `.ConfigureAwait(false)` on every `await`, `[LoggerMessage]` structured logging only, `ArgumentNullException.ThrowIfNull`, `CancellationToken` propagated everywhere.
3. **No Tests Right Now**.

---

## 2. Phase 3 Scope & Guardrails

### In Scope
1. Read `phase-1-output.md` and `phase-2-output.md`.
2. Implement `ApprovalPayloadHelper` (`Services/Internal/ApprovalPayloadHelper.cs`) for `JsonDocument` cloning, dot-path value extraction, Elsa-safe dictionary conversion, and UI action metadata merging/validation.
3. Implement `ApproverResolverService` (`Services/ApproverResolverService.cs`) covering all 6 grouped resolution methods.
4. Implement `ApprovalService` (`Services/ApprovalService.cs`) implementing `IApprovalService`.
5. Implement `ApprovalRuntimeBridge` (`Services/ApprovalRuntimeBridge.cs`) implementing `IApprovalRuntimeBridge`.
6. Implement `IApprovalDecisionService` & `ApprovalDecisionService` (`Services/ApprovalDecisionService.cs`) for listing caller-permitted actions, validating & applying decisions (single + parallel quorum/collect-all), adding concurrent review comments, and withdrawing documents.
7. Implement `ApprovalIntegrationEventPublisher` (`Events/ApprovalIntegrationEventPublisher.cs`) using FSH `IOutboxStore`.
8. Register all services in `ApprovalModule.ConfigureServices`.

### Out of Scope (Do NOT Touch in Phase 3)
- Do **not** create `Villsource.BuzMag.Approval.Workflows` (Phase 4) or HTTP endpoints / CQRS query handlers (Phase 5).
- Do **not** modify `Leave`, `Notifications`, or `Workflows` (Phase 6).

---

## 3. Detailed Step-by-Step Implementation Instructions

### Step 3.1 — `ApprovalPayloadHelper` & `ApprovalActionMetadataHelper` (`Services/Internal/`)

1. **`ApprovalPayloadHelper.cs`**:
   - **`CloneDocument(JsonDocument source)`**: `JsonDocument.Parse(source.RootElement.GetRawText())` so `ApprovalDocument` owns an undisposed copy even after the caller disposes their `JsonDocument`.
   - **`ToElsaCompatibleObject(JsonElement element)`**: Recursively converts `Object` → `Dictionary<string, object?>(StringComparer.OrdinalIgnoreCase)`, `Array` → `List<object?>`, `String` → `string`, `Number` → `decimal` (or `long`/`double`), `True`/`False` → `bool`, `Null` → `null`. **Why**: Passing a disposable `JsonDocument` or raw `JsonElement` directly into Elsa's runtime `Input` dictionary breaks Elsa Jint JS property navigation (`getInput('payload').leave.totalUnits`) or risks `ObjectDisposedException`.
   - **`TryExtractByPath(JsonElement root, string path, PayloadValueType targetType, object? defaultValue)`**:
     - Supports dot-notation paths (`"totalAmount"`, `"leave.totalUnits"`, `"$.items[0].price"` — strip optional leading `$.`).
     - Traverses case-insensitively across JSON object properties and array indices, converting the terminal element to `String`, `Decimal`, `Int`, `Bool`, `Date` (`DateTimeOffset` / `DateOnly`), or `Json` (`JsonObject` / `JsonNode`). Returns `(false, defaultValue)` when missing.

2. **`ApprovalActionMetadataHelper.cs`**:
   - **`BuildAllowedActionsJson(IReadOnlyList<string>? actions, string? customMetadataJson)`**:
     - Defaults `actions` to `["Approve", "Reject", "Return"]` when null/empty.
     - Parses `customMetadataJson` (if valid JSON object keyed by action name, e.g. `{ "Approve": {...}, "AskClarification": {...} }`; if the JSON itself is a single metadata object for a single `WaitAction`, accepts `{ "label": ... }` directly!).
     - Applies built-in defaults when not overridden by the workflow author:
       - `Approve`: `{ "label": "Approve", "variant": "primary", "icon": "check", "order": 10, "requiresComment": false, "fields": [] }`
       - `Return`: `{ "label": "Return", "variant": "warning", "icon": "corner-up-left", "order": 20, "requiresComment": true, "fields": [] }`
       - `Reject`: `{ "label": "Reject", "variant": "destructive", "icon": "x", "order": 30, "requiresComment": true, "fields": [] }`
       - `Acknowledge`: `{ "label": "Acknowledge", "variant": "secondary", "icon": "check-circle", "order": 15, "requiresComment": false, "fields": [] }`
       - Custom action `<Name>`: `{ "label": "<Humanized Name>", "variant": "outline", "order": 50, "requiresComment": false, "fields": [] }` merged with all user-supplied JSON properties (`color`, `icon`, `confirm`, `fields`, `uiHints`, etc. preserved verbatim!).
     - Serializes `IReadOnlyList<ApprovalActionDefinitionDto>` to `JsonDocument`.
   - **`ValidateSubmissionAgainstMetadata(ApprovalActionDefinitionDto actionDef, string? comment, string? actionInputJson)`**:
     - If `metadata.requiresComment == true` and `string.IsNullOrWhiteSpace(comment)` → throw FSH `CustomException` (HTTP 422 / 400) `"A comment is required for action '{actionDef.Action}'."`
     - If `metadata.fields` is a JSON array, check every field with `"required": true`: verify `actionInputJson` is a valid JSON object containing a non-null, non-empty property for `field.name` (and basic type check for `"number"` / `"boolean"`).

---

### Step 3.2 — `ApproverResolverService` (`Services/ApproverResolverService.cs`)

Inspect these two contracts before writing so every method call matches 100%:
- `src/VillsourceModules/People/Villsource.BuzMag.People.Contracts/Services/IPeopleDirectoryService.cs`
- `src/VillsourceModules/Organization/Villsource.BuzMag.Organization.Contracts/Services/IChainOfCommandService.cs`

Inject `ApprovalDbContext`, `IPeopleDirectoryService`, `IChainOfCommandService`, and `ILogger<ApproverResolverService>`.

Implement all 6 grouped resolvers (always filtering out reviewers with empty/null `UserId`, because an inbox reviewer must have an Identity `UserId` to authenticate and act; log a structured warning if a resolved `Person` has no bound `UserId`):

1. **`ResolveDirectAsync(DirectApproverKind kind, IReadOnlyCollection<string> targetIds, bool includeActing, string? documentTypeCode, ct)`**:
   - `DirectApproverKind.User`: Each non-empty ID is a `UserId`; look up `peopleDirectoryService.GetPersonByUserIdAsync(uid, cancellationToken: ct)` for optional `PersonRefId` & `FullName` (if user isn't linked to a `Person` yet, still allow `UserId` with `DisplayName = uid`!).
   - `DirectApproverKind.Person`: For each `personRefId`, call `GetPersonByRefIdAsync` → map `UserId`, `PersonRefId`, `FullName`.
   - `DirectApproverKind.Position`: Call `GetIncumbentsByPositionRefIdsAsync(targetIds, includeActing, cancellationToken: ct)` → map active incumbent workers (`Worker.UserId`, `Worker.PersonRefId`, `Worker.FullName`). Also check `chainOfCommandService.ResolveEffectiveDelegatesAsync(posRefId, documentTypeCode, cancellationToken: ct)` and include delegate position incumbents tagged with `DelegatedFromPersonRefId`!

2. **`ResolveDocumentActorAsync(workflowInstanceId, actorRole, ct)`**:
   - Load `(AnchorPersonRefId, AnchorUserId, AnchorName, InitiatorPersonRefId, InitiatorUserId, InitiatorName)` from `ApprovalDocuments` by `WorkflowInstanceId`.
   - Return `ApproverTargetDto` for `Anchor` or `Initiator` (resolving `UserId` via `GetPersonByRefIdAsync` if `AnchorUserId` was null at submission).

3. **`ResolveManagerAsync(workflowInstanceId, managerKind, subject, fallbackToOrgUnit, includeDelegates, ct)`**:
   - Load subject `PersonRefId` (`Anchor` or `Initiator`) + `DocumentType` from `ApprovalDocuments`.
   - `EffectiveManager`: Call `peopleDirectoryService.ResolveEffectiveManagerAsync(subjectPersonRefId, documentTypeCode: docType, fallbackToOuManager: fallbackToOrgUnit, climbToFirstActive: true, cancellationToken: ct)`. Map `EffectiveApproverWorkers` (and if `includeDelegates` & `IsDelegated`, also keep primary nominal manager incumbents or tag `DelegatedFromPersonRefId` so both principal and active delegate have permission!).
   - `DirectManager`: Get subject's primary seat `PositionRefId` via `GetPersonByRefIdAsync`, call `chainOfCommandService.ResolveDirectManagerAsync(posRefId, climbToFirstActive: true, cancellationToken: ct)`, then `GetPositionIncumbentsAsync`.
   - `DottedLineManager`: Call `chainOfCommandService.ResolveDottedLineManagerAsync(posRefId, cancellationToken: ct)`, then `GetPositionIncumbentsAsync`.

4. **`ResolveOrgUnitAsync(workflowInstanceId, scope, subject, specificOrgUnitRefId, ancestorLevel, includeDelegates, ct)`**:
   - `SpecificOrgUnit`: Call `chainOfCommandService.ResolveOuManagerFromOrgUnitAsync(specificOrgUnitRefId!, startFromParent: false, cancellationToken: ct)` → resolve `ManagerPosition` incumbents (+ active delegates if `includeDelegates`).
   - `SubjectOrgUnit`: Resolve subject person's `PrimarySeat.PositionRefId` → `ResolveOuManagerFromPositionAsync(posRefId, excludeSelf: true, cancellationToken: ct)`.
   - `AncestorOrgUnit`: Resolve subject's `PrimarySeat.OrgUnitRefId` → `ResolveOuLeadershipChainAsync(ouRefId, onlyUnitsWithManager: true, cancellationToken: ct)` → pick step at `StepsFromStart >= Math.Max(1, ancestorLevel)` (or top-most available).

5. **`ResolveReportingChainAsync(workflowInstanceId, mode, subject, minRankOrder, minLevelCategory, maxDepth, includeDelegates, ct)`**:
   - `AnyInReportingLine`: Call `peopleDirectoryService.ResolveApprovalChainAsync(subjectPersonRefId, documentTypeCode: docType, maxDepth: maxDepth, cancellationToken: ct)` → flatten all `EffectiveApproverWorkers` across steps in chain order!
   - `MinJobGrade`: Call `peopleDirectoryService.ResolveApproverByMinJobGradeAsync(subjectPersonRefId, minRankOrder, minLevelCategory, documentTypeCode: docType, cancellationToken: ct)` → map `EffectiveApproverWorkers`.

6. **`ResolveByAuthorityLimitAsync(workflowInstanceId, requiredAmount, currency, subject, includeDelegates, ct)`**:
   - Call `peopleDirectoryService.ResolveApproverByAmountLimitAsync(subjectPersonRefId, requiredAmount, currency, documentTypeCode: docType, cancellationToken: ct)` → map `EffectiveApproverWorkers`.

7. **`MergeAndDeduplicate`**:
   - Combines sequences and deduplicates by `UserId` (`StringComparer.OrdinalIgnoreCase`), preserving first-seen order.

---

### Step 3.3 — `ApprovalService` (`Services/ApprovalService.cs`)

Inject `ApprovalDbContext`, `IWorkflowDispatchGateway`, `IPeopleDirectoryService`, `ICurrentUser`, `IDocumentTypeRegistry` (optional/nullable check if source registered), and `ILogger<ApprovalService>`.

1. **`SubmitAsync(SubmitApprovalRequest request, CancellationToken ct)`**:
   - Validate `WorkflowDefinitionId`, `SourceRef.Source`, `SourceRef.DocumentType`, `SourceRef.DocumentNo`, `Actors.AnchorPersonRefId`, and `Payload`.
   - Enrich `Anchor` via `peopleDirectoryService.GetPersonByRefIdAsync(AnchorPersonRefId, cancellationToken: ct)` → capture `AnchorUserId` (if not supplied) and `AnchorName` (fallback to `AnchorPersonRefId`).
   - Enrich `Initiator`: resolve `InitiatorUserId` (from `request.Actors.InitiatorUserId`, else `currentUser.GetUserId()` if authenticated) and `InitiatorPersonRefId` (from request, else `GetPersonByUserIdAsync(initiatorUserId)`). Compute `isOnBehalf` (`true` when `InitiatorPersonRefId` differs from `AnchorPersonRefId`, or when `InitiatorUserId` differs from `AnchorUserId`).
   - Check active duplicate: if `ApprovalDocuments` already has a row for `(Source, DocumentType, DocumentNo)` with `Status` in `(Submitted, InReview)`, return `SubmitApprovalResult.Failure("ACTIVE_APPROVAL_EXISTS", "...")`.
   - Compute `attemptNo = (max existing AttemptNo for (Source, DocumentType, DocumentNo)) + 1`.
   - Pre-generate `string instanceId = VillsourceId.Key;` and `string correlationId = $"{source.ToLowerInvariant()}:{docType.ToLowerInvariant()}:{docNo}:{attemptNo}";`.
   - Create `ApprovalDocument` (`ApprovalDocument.Submit(...)`) with `PreferredInstanceId = instanceId` and `SaveChangesAsync(ct)` **before** calling `DispatchLatestPublishedAsync`!
     - **CRITICAL ORDERING**: Because Elsa runs synchronous start activities *inside* `DispatchLatestPublishedAsync`, the first activity (`OpenStageAsync` / `ReadPayload`) will immediately query `ApprovalDocuments` by `WorkflowInstanceId`! Saving `ApprovalDocument` with `PreferredInstanceId` first guarantees the row already exists when Elsa's first activity executes!
   - Build Elsa `Input` dictionary:
     - `[ApprovalWorkflowInputKeys.DocumentRefId] = doc.ReferenceId`
     - `[ApprovalWorkflowInputKeys.Source] = doc.Source`
     - `[ApprovalWorkflowInputKeys.DocumentType] = doc.DocumentType`
     - `[ApprovalWorkflowInputKeys.DocumentNo] = doc.DocumentNo`
     - `[ApprovalWorkflowInputKeys.AnchorPersonRefId] = doc.AnchorPersonRefId`
     - `[ApprovalWorkflowInputKeys.InitiatorPersonRefId] = doc.InitiatorPersonRefId`
     - `[ApprovalWorkflowInputKeys.IsOnBehalf] = doc.IsOnBehalf`
     - `[ApprovalWorkflowInputKeys.Payload] = ApprovalPayloadHelper.ToElsaCompatibleObject(request.Payload.RootElement)`
   - Call `workflowDispatchGateway.DispatchLatestPublishedAsync(new DispatchWorkflowRequest(request.WorkflowDefinitionId, correlationId, input, PreferredInstanceId: instanceId), ct)`.
   - If `!dispatch.Succeeded`: soft-delete / remove or mark faulted the uncommitted/failed `ApprovalDocument` row, `SaveChangesAsync(ct)`, and return `SubmitApprovalResult.Failure("WORKFLOW_DISPATCH_FAILED", dispatch.ErrorMessage ?? "Failed to dispatch workflow.")`.
   - Return `SubmitApprovalResult.Success(doc.ReferenceId, attemptNo, dispatch.WorkflowInstanceId!, correlationId)`.

2. **`CancelBySourceAsync(...)`**:
   - Find active (`!IsTerminal`) `ApprovalDocument` for `(source, documentType, documentNo)`. If none, return `false`.
   - Call `doc.Complete("Cancelled", ApprovalDocumentStatus.Cancelled, actorUserId, null, reason, null, DateTimeOffset.UtcNow)` (or dedicated `Cancel` method), `SaveChangesAsync(ct)`, and best-effort `await workflowDispatchGateway.CancelWorkflowInstanceAsync(doc.WorkflowInstanceId, ct)`.

3. **`GetBySourceAsync(...)`**:
   - Project latest attempt for `(source, documentType, documentNo)` + list of all `Attempts` (`ApprovalAttemptBriefDto`) into `ApprovalDocumentDetailDto`.

---

### Step 3.4 — `ApprovalRuntimeBridge` (`Services/ApprovalRuntimeBridge.cs`)

Implements `IApprovalRuntimeBridge` for Phase 4 Elsa activities:
- `GetExecutionContextAsync` & `ReadPayloadFieldAsync`: Load `ApprovalDocument` (`.AsNoTracking()`) by `WorkflowInstanceId` and extract context or JSON path via `ApprovalPayloadHelper`.
- `OpenStageAsync(OpenApprovalStageRequest request, ct)`:
  - Load tracked `ApprovalDocument` (including active `Stages` and `Reviews`) by `WorkflowInstanceId`.
  - If `request.Approvers` is null or empty, fall back to `approverResolverService.ResolveManagerAsync(request.WorkflowInstanceId, ManagerApproverKind.EffectiveManager, ApprovalSubjectKind.Anchor, fallbackToOrgUnit: true, includeDelegates: true, ct)` so default single-node `AwaitReview` / `OpenReview` works out of the box!
  - Deduplicate `approvers` by `UserId`. If `approvers.Count == 0`, return `new OpenApprovalStageResult(string.Empty, HasApprovers: false, AssignedCount: 0)` without opening a deadlocked stage (so the activity can immediately take its `NoApprover` fallback outcome!).
  - Build `AllowedActions` `JsonDocument` via `ApprovalActionMetadataHelper.BuildAllowedActionsJson(request.Actions, request.ActionMetadataJson)`.
  - Compute `requiredCount` (for `Single` / `FirstResponder` = `1`; for `ParallelAll` / `ParallelCollectAll` = `approvers.Count`; for `ParallelQuorum` = `Math.Clamp(request.RequiredCount, 1, approvers.Count)`).
  - Open stage on `ApprovalDocument` + create **all** `ApprovalReview` rows (`Status = Pending`) in **one** `SaveChangesAsync(ct)` transaction (for `Parallel*` modes, every reviewer immediately sees the document in their inbox without waiting in a queue!).
- `BindStageActionTriggerAsync(BindStageActionTriggerRequest request, ct)`:
  - Supports `StateMachine` `WaitAction` transition triggers! Finds the currently `Pending` `ApprovalStage` on the `ApprovalDocument` for `WorkflowInstanceId`, merges `(request.Action, request.ActionMetadataJson)` into `stage.AllowedActions`, stores a per-action bookmark map (`action -> request.BookmarkId`, e.g., inside stage bookmark JSON or dictionary so `ApprovalDecisionService` knows which specific `WaitAction` transition bookmark to resume when the user clicks `"Approve"` vs `"AskClarification"`!), and saves.
- `SetDocumentStatusAsync`, `EscalateActiveStageAsync` (marks pending reviews `Expired`/`Reassigned`, assigns fallback approvers on the active stage, logs `Escalated`), `AppendSystemLogAsync`, `SendNoticeAsync` (raises `ApprovalNoticeRequestedDomainEvent`), `CompleteDocumentAsync` (maps `"Approved"` → `ApprovalDocumentStatus.Approved`, `"Rejected"` → `Rejected`, `"Returned"` → `Returned`, `"Withdrawn"` → `Withdrawn`, `"Cancelled"` → `Cancelled`, any custom terminal outcome → `Approved` or `Completed` with `FinalOutcome = request.Outcome`), and `HandleEngineTerminationSafetyNetAsync`.

---

### Step 3.5 — `ApprovalDecisionService` (`Services/ApprovalDecisionService.cs`)

Define `public interface IApprovalDecisionService` (in `Villsource.BuzMag.Approval.Services`) for Phase 5 CQRS handlers:
- `Task<AvailableApprovalActionsDto> GetAvailableActionsForCurrentUserAsync(string documentRefId, CancellationToken cancellationToken = default)`
- `Task<SubmitApprovalActionResponse> SubmitActionAsync(SubmitApprovalActionCommand command, CancellationToken cancellationToken = default)`
- `Task<ApprovalLogItemDto> AddCommentAsync(string documentRefId, string comment, CancellationToken cancellationToken = default)`
- `Task<bool> WithdrawAsync(string documentRefId, string? reason, CancellationToken cancellationToken = default)`

Key implementation rules in `ApprovalDecisionService`:
1. **Strict `ApprovalReview` Permission Check**:
   - Resolve `currentUserId = currentUser.GetUserId().ToString()`.
   - Find the active `Pending` `ApprovalStage` on `ApprovalDocument`.
   - Match caller's `Pending` `ApprovalReview`:
     - Direct: `review.ReviewerUserId == currentUserId` (if `command.ReviewRefId` was specified, filter to it).
     - Dynamic Post-Open Delegation Fallback: If no direct `ApprovalReview` matches `currentUserId`, resolve caller's `PersonDirectoryDto` via `IPeopleDirectoryService.GetPersonByUserIdAsync(currentUserId)`. If caller has an active `PositionRefId`, call `IChainOfCommandService.ResolveActiveDelegatorsAsync(callerPosRefId, doc.DocumentType, cancellationToken: ct)` and check whether any pending reviewer on the stage holds one of those delegator positions! If matched, allow the action and record `OnBehalfOfPersonRefId = review.ReviewerPersonRefId`!
   - If no match on `POST`: throw `ForbiddenException("You do not have an active review assignment for this document.")`.
2. **Metadata Validation & Parallel Quorum Tallying**:
   - Look up the submitted `Action` (case-insensitive) in `stage.AllowedActions`. If not present → throw `CustomException` (400).
   - Validate `Comment` and `ActionInputJson` via `ApprovalActionMetadataHelper.ValidateSubmissionAgainstMetadata(...)`.
   - Update `review.RecordDecision(...)` and append `ActionTaken` `ApprovalLog`.
   - Evaluate whether `ApprovalStage` is now complete:
     - `Single` / `FirstResponder`: Completes immediately (`winningOutcome = action`); mark other `Pending` reviews on this stage as `Superseded`.
     - `ParallelAll`: If `action` is in `stage.ShortCircuitActions` (e.g. `Reject` / `Return`), completes immediately with `winningOutcome = action` and marks remaining `Pending` reviews `Superseded`. Otherwise completes when all reviews on the stage are `Reviewed` with `Approve` (`winningOutcome = "Approve"`). If all reviewed and any non-Approve existed (when `ShortCircuitActions` was empty), `winningOutcome` = most severe non-approve action (`Reject`, else `Return`, else last custom action).
     - `ParallelQuorum` / `ParallelPercent`: Short-circuit if `action` in `ShortCircuitActions`. Complete with `"Approve"` as soon as `approvedCount >= stage.RequiredCount` (or `>= RequiredPercent`) and mark remaining `Pending` reviews `Superseded`. If remaining pending reviews can no longer mathematically reach quorum, complete immediately with `"Reject"` (or leading negative decision) so the workflow never deadlocks!
     - `ParallelCollectAll`: Do **not** complete until **every** `ApprovalReview` on the stage has `Status == Reviewed` (lets all reviewers submit comments and decisions without cutting anyone off!). Once all have responded, pick `Approve` if `approvedCount > rejectedCount && returnedCount == 0`, else `Return` if `returnedCount > 0 && rejectedCount == 0`, else `Reject`.
   - Save DB changes (`SaveChangesAsync(ct)`), translating `DbUpdateConcurrencyException` to HTTP 409 `CustomException("This review was updated concurrently. Please refresh.")`.
   - **If `stageCompleted`**, determine target `bookmarkId` (either action-specific bookmark bound by `WaitAction` or `stage.BookmarkId`) and call `workflowDispatchGateway.ResumeBookmarkAsync(...)` passing `[ApprovalWorkflowInputKeys.ResumeStimulus] = stimulus`! Reload `ApprovalDocument` (`AsNoTracking`) after `ResumeBookmarkAsync` returns so `SubmitApprovalActionResponse` reflects the updated `DocumentStatus` and `IsProcessCompleted` (e.g., if `CompleteApproval` ran synchronously right after resume!).

---

### Step 3.6 — `ApprovalIntegrationEventPublisher` (`Events/ApprovalIntegrationEventPublisher.cs`)

Implement `public sealed partial class ApprovalIntegrationEventPublisher(IOutboxStore outboxStore, ILogger<ApprovalIntegrationEventPublisher> logger)` handling:
- `INotificationHandler<ApprovalReviewerAssignedDomainEvent>` → `outboxStore.AddAsync(new ApprovalReviewerAssignedIntegrationEvent(...), cancellationToken)`
- `INotificationHandler<ApprovalStatusChangedDomainEvent>` → `outboxStore.AddAsync(new ApprovalStatusChangedIntegrationEvent(...), cancellationToken)`
- `INotificationHandler<ApprovalDocumentCompletedDomainEvent>` → `outboxStore.AddAsync(new ApprovalCompletedIntegrationEvent(...), cancellationToken)`
- `INotificationHandler<ApprovalNoticeRequestedDomainEvent>` → `outboxStore.AddAsync(new ApprovalNoticeRequestedIntegrationEvent(...), cancellationToken)`

Register `IApprovalService`, `IApproverResolverService`, `IApprovalRuntimeBridge`, and `IApprovalDecisionService` as `Scoped` in `ApprovalModule.ConfigureServices`.

---

## 4. Verification Commands (Must Pass with 0 Warnings, 0 Errors)

```powershell
dotnet build src/Villsource.BuzMag.slnx
```

---

## 5. Mandatory Handoff Output File (`docs/plans/approval/handoffs/phase-3-output.md`)

Before ending your session, create `docs/plans/approval/handoffs/phase-3-output.md` containing:
1. **Build Status**: Confirmation of `0 Warning(s), 0 Error(s)` on `src/Villsource.BuzMag.slnx`.
2. **Created / Modified Files List**.
3. **Exact Service & Bridge Signatures for Phase 4 & Phase 5**:
   - Exact method signatures & parameter nuances of `IApproverResolverService` and `IApprovalRuntimeBridge` (especially how `OpenStageAsync`, `BindStageActionTriggerAsync`, and `ApprovalWorkflowInputKeys.ResumeStimulus` pass data to/from Elsa bookmarks — Phase 4 activities depend directly on this!).
   - Exact method signatures of `IApprovalDecisionService` (Phase 5 endpoints/handlers depend on this!).

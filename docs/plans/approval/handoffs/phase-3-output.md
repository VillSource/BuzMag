# Phase 3 Handoff Output — Core Services, Grouped Approver Resolver, Parallel Quorum Engine & FSH Outbox Eventing

## 1. Build Status

- `dotnet build src/VillsourceModules/Approval/Villsource.BuzMag.Approval/Villsource.BuzMag.Approval.csproj` (Debug): **Exit code 0 — 0 Warning(s), 0 Error(s)**.
- `dotnet build src/Villsource.BuzMag.slnx` (Debug, full solution): **Exit code 0 — 0 Warning(s), 0 Error(s)** (`Time Elapsed 00:01:04.00`).

---

## 2. Created / Modified Files List

### Created
- `src/VillsourceModules/Approval/Villsource.BuzMag.Approval/Services/Internal/ApprovalPayloadHelper.cs`
- `src/VillsourceModules/Approval/Villsource.BuzMag.Approval/Services/Internal/ApprovalActionMetadataHelper.cs`
- `src/VillsourceModules/Approval/Villsource.BuzMag.Approval/Services/Internal/ApprovalDocumentMapper.cs`
- `src/VillsourceModules/Approval/Villsource.BuzMag.Approval/Services/ApproverResolverService.cs`
- `src/VillsourceModules/Approval/Villsource.BuzMag.Approval/Services/ApprovalService.cs`
- `src/VillsourceModules/Approval/Villsource.BuzMag.Approval/Services/ApprovalRuntimeBridge.cs`
- `src/VillsourceModules/Approval/Villsource.BuzMag.Approval/Services/IApprovalDecisionService.cs`
- `src/VillsourceModules/Approval/Villsource.BuzMag.Approval/Services/ApprovalDecisionService.cs`
- `src/VillsourceModules/Approval/Villsource.BuzMag.Approval/Events/ApprovalIntegrationEventPublisher.cs`

### Modified
- `src/VillsourceModules/Approval/Villsource.BuzMag.Approval/ApprovalModule.cs` (registered `IApprovalService`, `IApproverResolverService`, `IApprovalRuntimeBridge`, and `IApprovalDecisionService` as `Scoped`)

---

## 3. Exact Service & Bridge Reference for Phase 4 & Phase 5

### 3.1 `IApproverResolverService` (`Villsource.BuzMag.Approval.Contracts.Services` → `ApproverResolverService`)

All resolvers filter out any person/worker without a bound Identity `UserId` (logging a structured warning) and deduplicate by `UserId` (`StringComparer.OrdinalIgnoreCase`) preserving first-seen order. `NotFoundException` from `IChainOfCommandService` is handled gracefully and returns empty results rather than faulting the workflow.

```csharp
Task<IReadOnlyList<ApproverTargetDto>> ResolveDirectAsync(
    DirectApproverKind kind,
    IReadOnlyCollection<string> targetIds,
    bool includeActing = true,
    string? documentTypeCode = null,
    CancellationToken cancellationToken = default);

Task<IReadOnlyList<ApproverTargetDto>> ResolveDocumentActorAsync(
    string workflowInstanceId,
    ApprovalSubjectKind actorRole,
    CancellationToken cancellationToken = default);

Task<IReadOnlyList<ApproverTargetDto>> ResolveManagerAsync(
    string workflowInstanceId,
    ManagerApproverKind managerKind,
    ApprovalSubjectKind subject = ApprovalSubjectKind.Anchor,
    bool fallbackToOrgUnit = true,
    bool includeDelegates = true,
    CancellationToken cancellationToken = default);

Task<IReadOnlyList<ApproverTargetDto>> ResolveOrgUnitAsync(
    string workflowInstanceId,
    OrgUnitApproverScope scope,
    ApprovalSubjectKind subject = ApprovalSubjectKind.Anchor,
    string? specificOrgUnitRefId = null,
    int ancestorLevel = 1,
    bool includeDelegates = true,
    CancellationToken cancellationToken = default);

Task<IReadOnlyList<ApproverTargetDto>> ResolveReportingChainAsync(
    string workflowInstanceId,
    ReportingChainMode mode,
    ApprovalSubjectKind subject = ApprovalSubjectKind.Anchor,
    int? minRankOrder = null,
    string? minLevelCategory = null,
    int maxDepth = 10,
    bool includeDelegates = true,
    CancellationToken cancellationToken = default);

Task<IReadOnlyList<ApproverTargetDto>> ResolveByAuthorityLimitAsync(
    string workflowInstanceId,
    decimal requiredAmount,
    string currency,
    ApprovalSubjectKind subject = ApprovalSubjectKind.Anchor,
    bool includeDelegates = true,
    CancellationToken cancellationToken = default);

IReadOnlyList<ApproverTargetDto> MergeAndDeduplicate(
    IEnumerable<ApproverTargetDto>? existing,
    IEnumerable<ApproverTargetDto>? additional);
```

**Delegation Semantics**:
- When `includeDelegates = true` and a nominal manager/position has active delegates, **both** active delegate incumbents (tagged with `DelegatedFromPersonRefId` / `DelegatedFromName`) and nominal incumbents are returned so either party can act.
- For `DirectApproverKind.User`, users not yet linked to a `Person` record are still returned with `PersonRefId = null` and `DisplayName = userId`.

---

### 3.2 `IApprovalRuntimeBridge` (`Villsource.BuzMag.Approval.Contracts.Services` → `ApprovalRuntimeBridge`) — For Phase 4 Elsa Activities

```csharp
Task<ApprovalExecutionContextDto?> GetExecutionContextAsync(
    string workflowInstanceId,
    CancellationToken cancellationToken = default);

Task<(bool Found, object? Value)> ReadPayloadFieldAsync(
    string workflowInstanceId,
    string path,
    PayloadValueType valueType,
    object? defaultValue = null,
    CancellationToken cancellationToken = default);

Task<OpenApprovalStageResult> OpenStageAsync(
    OpenApprovalStageRequest request,
    CancellationToken cancellationToken = default);

Task BindStageActionTriggerAsync(
    BindStageActionTriggerRequest request,
    CancellationToken cancellationToken = default);

Task SetDocumentStatusAsync(
    string workflowInstanceId,
    string businessStatus,
    string? stageName = null,
    bool notifySource = true,
    CancellationToken cancellationToken = default);

Task<bool> EscalateActiveStageAsync(
    EscalateStageRequest request,
    CancellationToken cancellationToken = default);

Task AppendSystemLogAsync(
    string workflowInstanceId,
    string action,
    string note,
    string? dataJson = null,
    CancellationToken cancellationToken = default);

Task SendNoticeAsync(
    string workflowInstanceId,
    NoticeRecipientKind recipientKind,
    IReadOnlyCollection<string>? customTargetUserIds,
    string title,
    string message,
    CancellationToken cancellationToken = default);

Task CompleteDocumentAsync(
    CompleteApprovalDocumentRequest request,
    CancellationToken cancellationToken = default);

Task HandleEngineTerminationSafetyNetAsync(
    string workflowInstanceId,
    bool isFaulted,
    bool isCancelled,
    string? reason = null,
    CancellationToken cancellationToken = default);
```

#### Critical Phase 4 Bookmark & Stimulus Conventions
1. **Single-Activity Pattern (`AwaitReview`)**:
   - Pass the created Elsa `BookmarkId` in `OpenApprovalStageRequest.BookmarkId`.
   - If `request.Approvers` is `null`/empty, `OpenStageAsync` automatically falls back to `ResolveManagerAsync(..., ManagerApproverKind.EffectiveManager, ApprovalSubjectKind.Anchor, fallbackToOrgUnit: true, includeDelegates: true)`.
   - If zero approvers resolve, `OpenStageAsync` returns `OpenApprovalStageResult("", HasApprovers: false, AssignedCount: 0)` **without** creating a deadlocked stage — the Elsa activity should immediately complete with its `NoApprover` outcome (and not suspend on a bookmark).
   - If `request.Actions` is `null`/empty while `BookmarkId` is provided, defaults to `["Approve", "Reject", "Return"]` with built-in UI metadata.
   - If `request.ShortCircuitActions` is `null`, defaults to `["Reject", "Return"]` for `ParallelAll` / `ParallelQuorum` / `ParallelPercent`, and `[]` for `Single` / `FirstResponder` / `ParallelCollectAll`. Passing an explicit empty list `[]` overrides this and disables short-circuiting.
2. **StateMachine Pattern (`OpenReview` + multiple `WaitAction` triggers)**:
   - `OpenReview` calls `OpenStageAsync` with `BookmarkId = null`. When `BookmarkId` is `null` and `Actions` is `null`/empty, `AllowedActions` starts as `[]` so no unwired ghost buttons render before `WaitAction` activities execute.
   - Each `WaitAction` transition activity creates its own Elsa bookmark and calls `BindStageActionTriggerAsync(new BindStageActionTriggerRequest(workflowInstanceId, action, actionMetadataJson, bookmarkId))`.
   - `BindStageActionTriggerAsync` merges the action + UI metadata (supporting either a keyed map `{ "AskClarification": { ... } }` or a direct metadata object `{ "label": ..., "requiresComment": true, "fields": [...] }`) into `ApprovalStage.AllowedActions` (`jsonb`) and stores the action-specific `bookmarkId` inside that entry (never exposed in `ApprovalActionDefinitionDto` API responses and not limited by `ApprovalStage.BookmarkId`'s 256-char column length).
3. **Resuming Bookmarks & Reading `ApprovalResumeStimulus`**:
   - When `ApprovalDecisionService.SubmitActionAsync` completes a stage, it resolves the target bookmark in priority order:
     1. Action-specific `bookmarkId` bound via `BindStageActionTriggerAsync` for `winningOutcome`
     2. `review.BookmarkIdOverride`
     3. `stage.BookmarkId`
   - It calls `IWorkflowDispatchGateway.ResumeBookmarkAsync` with `Input` dictionary containing:
     - Key: `ApprovalWorkflowInputKeys.ResumeStimulus` (`"__approvalResumeStimulus"`)
     - Value: `ApprovalResumeStimulus` record (`OutcomeAction`, `IsCustomAction`, `ActorUserId`, `ActorPersonRefId`, `Comment`, `ActionInputJson`, `ApprovedCount`, `RejectedCount`, `AllReviewsJson`).
   - Phase 4 resume callbacks in `AwaitReview` / `WaitAction` read `context.GetWorkflowInput<ApprovalResumeStimulus>(ApprovalWorkflowInputKeys.ResumeStimulus)` (or via `context.WorkflowExecutionContext.Input`).
4. **Payload Input Keys on Workflow Dispatch (`ApprovalService.SubmitAsync`)**:
   - `ApprovalDocument` is persisted with `PreferredInstanceId` **before** `IWorkflowDispatchGateway.DispatchLatestPublishedAsync` is invoked so synchronous first activities immediately find the document by `WorkflowInstanceId`.
   - `ApprovalWorkflowInputKeys.Payload` (`"payload"`) is recursively converted to Elsa/Jint-safe `Dictionary<string, object?>` / `List<object?>` / primitives via `ApprovalPayloadHelper.ToElsaCompatibleObject`.
5. **Outcome-to-Status Mapping in `CompleteDocumentAsync`**:
   - `"Approve"` / `"Approved"` → `ApprovalDocumentStatus.Approved`
   - `"Reject"` / `"Rejected"` → `ApprovalDocumentStatus.Rejected`
   - `"Return"` / `"Returned"` → `ApprovalDocumentStatus.Returned`
   - `"Withdraw"` / `"Withdrawn"` → `ApprovalDocumentStatus.Withdrawn`
   - `"Cancel"` / `"Cancelled"` → `ApprovalDocumentStatus.Cancelled`
   - `"Faulted"` → `ApprovalDocumentStatus.Faulted`
   - Any other custom terminal outcome → `ApprovalDocumentStatus.Approved` (with `FinalOutcome` preserving the exact custom outcome string).

---

### 3.3 `IApprovalDecisionService` (`Villsource.BuzMag.Approval.Services` → `ApprovalDecisionService`) — For Phase 5 Endpoints & CQRS Handlers

```csharp
public interface IApprovalDecisionService
{
    Task<AvailableApprovalActionsDto> GetAvailableActionsForCurrentUserAsync(
        string documentRefId,
        CancellationToken cancellationToken = default);

    Task<SubmitApprovalActionResponse> SubmitActionAsync(
        SubmitApprovalActionCommand command,
        CancellationToken cancellationToken = default);

    Task<ApprovalLogItemDto> AddCommentAsync(
        string documentRefId,
        string comment,
        CancellationToken cancellationToken = default);

    Task<bool> WithdrawAsync(
        string documentRefId,
        string? reason,
        CancellationToken cancellationToken = default);
}
```

**HTTP Exception Semantics**:
- `NotFoundException` (404): `DocumentRefId` not found.
- `ForbiddenException` (403): Caller is unauthenticated, has no direct or active post-open delegated `Pending` `ApprovalReview` (for `SubmitActionAsync`), is not a document participant (for `AddCommentAsync`), or is not Initiator/Anchor or `AllowWithdrawal == false` (for `WithdrawAsync`).
- `CustomException` (400): Action not in stage's `AllowedActions`, invalid `ActionInputJson`, or commenting on a terminal document.
- `CustomException` (422): Missing required comment (`requiresComment: true`) or missing/invalid typed required `fields` defined in action metadata.
- `CustomException` (409): Document already terminal, no pending stage, or concurrent update (`DbUpdateConcurrencyException` on PostgreSQL `xmin`).

**Quorum Engine Summary (`SubmitActionAsync`)**:
- Reassigned/Expired/Cancelled reviews (e.g. from prior escalations on the same stage) are excluded from quorum denominators.
- `Single` / `FirstResponder`: Completes immediately on first action; remaining pending reviews marked `Superseded`.
- `ParallelAll`: Short-circuits on `ShortCircuitActions`; otherwise waits for all reviewers (`Approve` if all positive, else most severe non-approve outcome).
- `ParallelQuorum` / `ParallelPercent`: Short-circuits on `ShortCircuitActions`, completes immediately with `Approve` when quorum reached, or completes immediately with negative outcome when `approvedCount + pending.Count < requiredApprovals` (deadlock prevention).
- `ParallelCollectAll`: Waits until every active reviewer responds before tallying (`Approve` if `approvedCount > rejectedCount && returnedCount == 0`, `Return` if `returnedCount > 0 && rejectedCount == 0`, else `Reject` or last custom action).
- Reloads `ApprovalDocument` (`AsNoTracking`) after `ResumeBookmarkAsync` so `SubmitApprovalActionResponse` returns post-resume `DocumentStatus`, `BusinessStatus`, and `IsProcessCompleted`.

---

### 3.4 FSH Outbox Eventing (`ApprovalIntegrationEventPublisher`)

- Subscribes to `ApprovalReviewerAssignedDomainEvent`, `ApprovalStatusChangedDomainEvent`, `ApprovalDocumentCompletedDomainEvent`, and `ApprovalNoticeRequestedDomainEvent` via Mediator `INotificationHandler<T>`.
- Writes directly to FSH's global `FSH.Framework.Eventing.Outbox.IOutboxStore` (`await outboxStore.AddAsync(integrationEvent, cancellationToken).ConfigureAwait(false)`).
- Populates `TenantId` from `IMultiTenantContextAccessor<AppTenantInfo>` whenever the domain event's `TenantId` is null.
- `ApprovalRuntimeBridge.SendNoticeAsync` includes a post-`SaveChangesAsync` fallback flush via `IPublisher` in case EF Core skips `SavedChangesAsync` when zero mapped columns were modified.
- `ApprovalModule` does **not** call `AddEventingForDbContext<ApprovalDbContext>()`, respecting the single global FSH outbox dispatcher registered by `IdentityModule`.

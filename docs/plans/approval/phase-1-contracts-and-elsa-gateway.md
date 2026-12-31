# Phase 1 of 6 — Elsa Bookmark Gateway & `Villsource.BuzMag.Approval.Contracts`

> **Execution Session Guide**
> - **Recommended Model & Effort**: **Gemini Helium (`Medium` effort)** *(Alternative: `Gemini Helium (High)`)*
> - **Why**: Phase 1 consists of pure C# contract records, enums, service interfaces, permissions, integration event records, and a 35-line bookmark resume wrapper in `Elsa`. Minimal reasoning branching; ideal for fast, low-token execution on Helium.
> - **Prior Phase Handoff Input**: *None (Phase 1 is the root phase).*
> - **Required Handoff Output**: Must write `docs/plans/approval/handoffs/phase-1-output.md` before finishing.
> - **Testing Policy**: **Do NOT create any test projects or write unit/integration tests** (testing is intentionally deferred). Verify strictly via `dotnet build`.

---

## 1. System & Architecture Overview (Read First)

You are implementing **Phase 1 of 6** of the **Approval Module** (`src/VillsourceModules/Approval`) in the **Villsource BuzMag** modular monolith (.NET 10, EF Core 10, PostgreSQL, Finbuckle Multitenancy, Mediator 3.x, Elsa 3.11.3, FullStackHero architecture).

### 1.1 Module Purpose & Architectural Boundaries
- **`src/VillsourceModules/Elsa`** hosts the extended Elsa 3.11.3 workflow runtime, configured with **auto-retention cleanup** (cancelled workflows deleted after 7 days; finished workflows deleted after 30 days).
- Because Elsa purges finished workflow instances, **`src/VillsourceModules/Approval`** is the **permanent system-of-record** for:
  1. Documents submitted for approval (`Source`, `DocumentType`, `DocumentNo`, `Anchor` owner vs. `Initiator` submitter, `JsonDocument` payload, status, and final `ResultPayload`).
  2. Active & historical stages and reviewer permissions (`ApprovalReview` — used by the API to authorize who can review/comment/act, supporting both **sequential multi-step PO/PR approvals** and **concurrent no-queue parallel Project Document reviews**).
  3. Permanent append-only `ApprovalLog` audit entries.
- **Three-Project Module Layout** (under `src/VillsourceModules/Approval/`):
  1. `Villsource.BuzMag.Approval.Contracts` *(Created in Phase 1)* — Pure contracts (zero EF Core, zero Elsa NuGet dependency). Only public API other modules may reference.
  2. `Villsource.BuzMag.Approval` *(Created in Phase 2–3, endpoints in Phase 5)* — Runtime FSH module (`ApprovalDbContext` in schema `approval`, DDD aggregates, services, FSH `IOutboxStore` event publishing, HTTP endpoints).
  3. `Villsource.BuzMag.Approval.Workflows` *(Created in Phase 4)* — Satellite Elsa activities & read-only C# example workflows (`StateMachine`, `Flowchart`, `Sequence`). References **only** `Elsa.Core` and `Approval.Contracts` so activities contain zero domain/DB logic.

### 1.2 Non-Negotiable FSH Golden Rules
1. **Module Boundaries**: Modules only reference `.Contracts` projects of other modules, never runtime projects.
2. **Do NOT modify `src/BuildingBlocks`**: Protected shared framework.
3. **TreatWarningsAsErrors is ON**: File-scoped namespaces, 4-space indent, explicit null guards (`ArgumentNullException.ThrowIfNull`), `is null` / `is not null`, `.ConfigureAwait(false)` on every `await`, `[LoggerMessage]` structured logging only (never string interpolation in logs), `CancellationToken cancellationToken = default` on async service methods.
4. **No Tests Right Now**: Do not create `Villsource.BuzMag.Approval.Tests`.

---

## 2. Phase 1 Scope & Guardrails

### In Scope
1. Extend `IWorkflowDispatchGateway` in `Villsource.BuzMag.Elsa.Contracts` and `WorkflowDispatchGateway` in `Villsource.BuzMag.Elsa` with `ResumeBookmarkAsync` (and optional `PreferredInstanceId` support on `DispatchWorkflowRequest`).
2. Create `src/VillsourceModules/Approval/Villsource.BuzMag.Approval.Contracts/Villsource.BuzMag.Approval.Contracts.csproj` and add it to `src/Villsource.BuzMag.slnx` under solution folder `/VillsourceModules/Approval/`.
3. Implement all public contracts in `Villsource.BuzMag.Approval.Contracts`:
   - `ApprovalContractsMarker`
   - `Authorization/ApprovalPermissions.cs`
   - `Constants/` (status/mode enums, grouped approver selector enums, well-known workflow input keys)
   - `Dtos/` (document, stage, review, log, action UI metadata, and resolved approver DTOs)
   - `Services/` (`IApprovalService`, `IApproverResolverService`, `IApprovalRuntimeBridge`)
   - `Events/` (`IIntegrationEvent` contracts for reviewer assignment, status change, completion, and FYI notices)
   - `v1/` (Mediator `ICommand<T>` and `IQuery<T>` contracts for all Phase 5 HTTP endpoints)

### Out of Scope (Do NOT Touch in Phase 1)
- Do **not** create `Villsource.BuzMag.Approval` (runtime) or `Villsource.BuzMag.Approval.Workflows` yet.
- Do **not** modify `Leave`, `Notifications`, `Workflows`, `Api/Program.cs`, or `DbMigrator/Program.cs`.

---

## 3. Detailed Step-by-Step Implementation Instructions

### Step 1.1 — Extend `IWorkflowDispatchGateway` in `Villsource.BuzMag.Elsa.Contracts`

Inspect first:
- `src/VillsourceModules/Elsa/Villsource.BuzMag.Elsa.Contracts/Services/IWorkflowDispatchGateway.cs`
- `src/VillsourceModules/Elsa/Villsource.BuzMag.Elsa/Services/WorkflowDispatchGateway.cs`

Update `IWorkflowDispatchGateway.cs` (preserve backward compatibility with existing callers while adding bookmark resume and optional `PreferredInstanceId`):

```csharp
namespace Villsource.BuzMag.Elsa.Contracts.Services;

public sealed record DispatchWorkflowRequest(
    string WorkflowDefinitionId,
    string CorrelationId,
    IReadOnlyDictionary<string, object?> Input,
    string? PreferredInstanceId = null);

public sealed record DispatchWorkflowResult(
    bool Succeeded,
    string? WorkflowInstanceId,
    int? WorkflowVersion,
    string? ErrorMessage = null)
{
    public static DispatchWorkflowResult Success(string instanceId, int version) => new(true, instanceId, version, null);
    public static DispatchWorkflowResult Failure(string errorMessage) => new(false, null, null, errorMessage);
}

public sealed record ResumeWorkflowBookmarkRequest(
    string WorkflowInstanceId,
    string BookmarkId,
    IReadOnlyDictionary<string, object?>? Input = null);

public sealed record ResumeWorkflowBookmarkResult(
    bool Succeeded,
    bool BookmarkFound,
    string? ErrorMessage = null)
{
    public static ResumeWorkflowBookmarkResult Success() => new(true, true, null);
    public static ResumeWorkflowBookmarkResult NotFound(string? message = null) =>
        new(false, false, message ?? "Matching active workflow bookmark was not found.");
    public static ResumeWorkflowBookmarkResult Failure(string errorMessage) => new(false, true, errorMessage);
}

public interface IWorkflowDispatchGateway
{
    Task<DispatchWorkflowResult> DispatchLatestPublishedAsync(
        DispatchWorkflowRequest request,
        CancellationToken cancellationToken = default);

    Task<ResumeWorkflowBookmarkResult> ResumeBookmarkAsync(
        ResumeWorkflowBookmarkRequest request,
        CancellationToken cancellationToken = default);

    Task<bool> CancelWorkflowInstanceAsync(
        string workflowInstanceId,
        CancellationToken cancellationToken = default);
}
```

Update `WorkflowDispatchGateway.cs` in `Villsource.BuzMag.Elsa`:
- Inject `IBookmarkStore` and `IBookmarkResumer` (from `Elsa.Workflows.Runtime`) alongside `IWorkflowRuntime` and `IWorkflowDefinitionStore`.
- In `DispatchLatestPublishedAsync`: if `!string.IsNullOrWhiteSpace(request.PreferredInstanceId)`, call `await workflowRuntime.CreateClientAsync(request.PreferredInstanceId.Trim(), cancellationToken).ConfigureAwait(false)`; otherwise `await workflowRuntime.CreateClientAsync(cancellationToken).ConfigureAwait(false)`.
- Implement `ResumeBookmarkAsync`:
  1. Validate `WorkflowInstanceId` and `BookmarkId` are non-empty.
  2. Probe `IBookmarkStore.FindAsync(new BookmarkFilter { WorkflowInstanceId = request.WorkflowInstanceId.Trim(), BookmarkId = request.BookmarkId.Trim() }, cancellationToken).ConfigureAwait(false)`. If `null`, return `ResumeWorkflowBookmarkResult.NotFound()`.
  3. Build `ResumeBookmarkOptions` (`Input = inputCopy` copying non-null entries from `request.Input`).
  4. Call `await bookmarkResumer.ResumeAsync(new BookmarkFilter { WorkflowInstanceId = request.WorkflowInstanceId.Trim(), BookmarkId = request.BookmarkId.Trim() }, options, cancellationToken).ConfigureAwait(false)` and return `ResumeWorkflowBookmarkResult.Success()` when `result.Matched` (check exact Elsa 3.11 `ResumeBookmarkResult` property in IDE/compiler; if `IBookmarkResumer.ResumeAsync(string bookmarkId, IDictionary<string, object> input, CancellationToken)` is cleaner, verify via `BookmarkFilter` first so cross-instance mismatch is impossible, then resume!).

---

### Step 1.2 — Create `Villsource.BuzMag.Approval.Contracts.csproj` & Register in `Villsource.BuzMag.slnx`

Create `src/VillsourceModules/Approval/Villsource.BuzMag.Approval.Contracts/Villsource.BuzMag.Approval.Contracts.csproj`:

```xml
<Project Sdk="Microsoft.NET.Sdk">

  <PropertyGroup>
    <TargetFramework>net10.0</TargetFramework>
    <ImplicitUsings>enable</ImplicitUsings>
    <Nullable>enable</Nullable>
    <RootNamespace>Villsource.BuzMag.Approval.Contracts</RootNamespace>
    <AssemblyName>Villsource.BuzMag.Approval.Contracts</AssemblyName>
  </PropertyGroup>

  <ItemGroup>
    <PackageReference Include="Mediator.Abstractions" />
  </ItemGroup>

  <ItemGroup>
    <ProjectReference Include="..\..\..\BuildingBlocks\Eventing.Abstractions\Eventing.Abstractions.csproj" />
    <ProjectReference Include="..\..\..\BuildingBlocks\Shared\Shared.csproj" />
  </ItemGroup>

</Project>
```

> **Purity Rule**: Do **NOT** reference `Elsa`, `Microsoft.EntityFrameworkCore`, or any runtime module project in `Villsource.BuzMag.Approval.Contracts.csproj`.

Register in `src/Villsource.BuzMag.slnx` inside a new folder `/VillsourceModules/Approval/`:
```xml
  <Folder Name="/VillsourceModules/Approval/">
    <Project Path="VillsourceModules/Approval/Villsource.BuzMag.Approval.Contracts/Villsource.BuzMag.Approval.Contracts.csproj" />
  </Folder>
```

Create marker `ApprovalContractsMarker.cs` in root namespace `Villsource.BuzMag.Approval.Contracts`:
```csharp
namespace Villsource.BuzMag.Approval.Contracts;

public sealed class ApprovalContractsMarker;
```

---

### Step 1.3 — Create Permissions & Constants

1. **`Authorization/ApprovalPermissions.cs`** (check `src/VillsourceModules/Leave/Villsource.BuzMag.Leave.Contracts/Authorization/LeavePermissions.cs` first to match the exact `FshPermission` record construction signature used in this repo!):
   - Resource group / constants:
     - `ApprovalPermissions.Documents.View` (`"Permissions.Approvals.Documents.View"`, IsBasic: `true`)
     - `ApprovalPermissions.Documents.Withdraw` (`"Permissions.Approvals.Documents.Withdraw"`, IsBasic: `true`)
     - `ApprovalPermissions.Inbox.View` (`"Permissions.Approvals.Inbox.View"`, IsBasic: `true`)
     - `ApprovalPermissions.Actions.View` (`"Permissions.Approvals.Actions.View"`, IsBasic: `true`)
     - `ApprovalPermissions.Actions.Execute` (`"Permissions.Approvals.Actions.Execute"`, IsBasic: `true`)
     - `ApprovalPermissions.Comments.Create` (`"Permissions.Approvals.Comments.Create"`, IsBasic: `true`)
     - Expose `public static IReadOnlyList<FshPermission> All { get; }`.

2. **`Constants/ApprovalEnums.cs`**:
   Define clean enums (serialized as strings by `Program.cs`'s `JsonStringEnumConverter`):
   - `ApprovalDocumentStatus`: `Submitted`, `InReview`, `Approved`, `Rejected`, `Returned`, `Withdrawn`, `Cancelled`, `Faulted`
   - `ApprovalStageMode`:
     - `Single` (1 reviewer)
     - `FirstResponder` (pool of N candidates; first authorized decision completes the stage)
     - `ParallelAll` (concurrent review, no queue; ALL assigned reviewers must approve)
     - `ParallelQuorum` (concurrent review, no queue; at least `RequiredCount` reviewers must approve)
     - `ParallelPercent` (concurrent review, no queue; at least `RequiredPercent`% must approve)
     - `ParallelCollectAll` (concurrent review, no queue; waits until all N reviewers have submitted their review/comment, then resolves majority/winning action)
   - `ApprovalStageStatus`: `Pending`, `Completed`, `Cancelled`, `Expired`
   - `ApprovalReviewStatus`: `Pending`, `Reviewed`, `Superseded`, `Reassigned`, `Expired`, `Cancelled`
   - `ApprovalLogEventType`: `Submitted`, `StageOpened`, `ReviewerAssigned`, `Commented`, `ActionTaken`, `StatusChanged`, `Escalated`, `Withdrawn`, `Cancelled`, `Completed`, `AutoDecision`, `Faulted`
   - `ApprovalSubmissionScope`: `Self`, `OnBehalfOfOthers`, `All`
   - **Grouped Approver Selector Enums** (keeps Elsa Studio activities grouped with minimal inputs per activity!):
     - `DirectApproverKind`: `User`, `Person`, `Position`
     - `ApprovalSubjectKind`: `Anchor`, `Initiator`
     - `ManagerApproverKind`: `EffectiveManager`, `DirectManager`, `DottedLineManager`
     - `OrgUnitApproverScope`: `SubjectOrgUnit`, `AncestorOrgUnit`, `SpecificOrgUnit`
     - `ReportingChainMode`: `AnyInReportingLine`, `MinJobGrade`
     - `NoticeRecipientKind`: `Anchor`, `Initiator`, `Both`, `SpecificTargets`
     - `PayloadValueType`: `String`, `Decimal`, `Int`, `Bool`, `Date`, `Json`

3. **`Constants/ApprovalBuiltInActions.cs` & `Constants/ApprovalWorkflowInputKeys.cs`**:
   - Built-in action names (`Approve = "Approve"`, `Reject = "Reject"`, `Return = "Return"`, `Withdraw = "Withdraw"`, `Acknowledge = "Acknowledge"`) + helper `bool IsBuiltIn(string action)` and `string NormalizeActionKey(string action)`.
   - Well-known Elsa input/stimulus keys:
     - `DocumentRefId = "approvalDocumentRefId"`
     - `Source = "source"`
     - `DocumentType = "documentType"`
     - `DocumentNo = "documentNo"`
     - `AnchorPersonRefId = "anchorPersonRefId"`
     - `InitiatorPersonRefId = "initiatorPersonRefId"`
     - `IsOnBehalf = "isOnBehalf"`
     - `Payload = "payload"`
     - `ResumeStimulus = "__approvalResumeStimulus"`

---

### Step 1.4 — Create DTOs (`Dtos/`)

1. **`Dtos/ApproverTargetDto.cs`**:
   ```csharp
   namespace Villsource.BuzMag.Approval.Contracts.Dtos;

   public sealed record ApproverTargetDto(
       string UserId,
       string? PersonRefId,
       string DisplayName,
       string ResolvedByRule,
       string? DelegatedFromPersonRefId = null,
       string? DelegatedFromName = null);
   ```

2. **`Dtos/ApprovalActionMetadataDtos.cs`**:
   ```csharp
   using System.Text.Json;

   namespace Villsource.BuzMag.Approval.Contracts.Dtos;

   /// <summary>
   /// Persisted definition of an allowed action on an ApprovalStage, including its merged UI metadata JSON
   /// so the frontend knows how to render standard and custom action buttons/dialogs.
   /// </summary>
   public sealed record ApprovalActionDefinitionDto(
       string Action,
       bool IsCustom,
       JsonElement Metadata);

   public sealed record AvailableApprovalActionsDto(
       string DocumentRefId,
       string? ReviewRefId,
       string? StageRefId,
       string? StageName,
       string? Instructions,
       bool CanAct,
       bool CanComment,
       bool CanWithdraw,
       IReadOnlyList<ApprovalActionDefinitionDto> Actions);
   ```

3. **`Dtos/ApprovalDocumentDtos.cs`**:
   - `ApprovalDocumentSummaryDto` (for `my-submissions` and `submitted-for-me` lists: `DocumentRefId`, `Source`, `DocumentType`, `DocumentNo`, `SourceDocumentRefId`, `SourceUrl`, `AttemptNo`, `Title`, `AnchorPersonRefId`, `AnchorUserId`, `AnchorName`, `InitiatorPersonRefId`, `InitiatorUserId`, `InitiatorName`, `IsOnBehalf`, `Status`, `BusinessStatus`, `CurrentStageName`, `PendingReviewerNames`, `FinalOutcome`, `SubmittedAtUtc`, `CompletedAtUtc`)
   - `ApprovalInboxItemDto` (for `inbox` Waiting My Action list: `ReviewRefId`, `DocumentRefId`, `StageRefId`, `Source`, `DocumentType`, `DocumentNo`, `SourceDocumentRefId`, `SourceUrl`, `Title`, `StageName`, `Instructions`, `StageMode`, `AnchorPersonRefId`, `AnchorName`, `InitiatorPersonRefId`, `InitiatorName`, `IsOnBehalf`, `ResolvedByRule`, `DelegatedFromPersonRefId`, `DelegatedFromName`, `Status`, `BusinessStatus`, `Payload` (`JsonElement`), `AssignedAtUtc`, `DueAtUtc`, `IsOverdue`)
   - `ApprovalInboxCountDto(int TotalPending, int OverdueCount)`
   - `ApprovalReviewItemDto` (`ReviewRefId`, `ReviewerUserId`, `ReviewerPersonRefId`, `ReviewerName`, `ResolvedByRule`, `DelegatedFromPersonRefId`, `Status`, `Decision`, `IsCustomAction`, `Comment`, `ActionInput` (`JsonElement?`), `AssignedAtUtc`, `DueAtUtc`, `ReviewedAtUtc`)
   - `ApprovalStageDetailDto` (`StageRefId`, `StageOrder`, `StageName`, `Instructions`, `Mode`, `RequiredCount`, `AllowWithdrawal`, `Status`, `Outcome`, `OpenedAtUtc`, `DueAtUtc`, `CompletedAtUtc`, `IReadOnlyList<ApprovalReviewItemDto> Reviews`)
   - `ApprovalAttemptBriefDto(string DocumentRefId, int AttemptNo, ApprovalDocumentStatus Status, string? FinalOutcome, DateTimeOffset SubmittedAtUtc, DateTimeOffset? CompletedAtUtc)`
   - `ApprovalDocumentDetailDto` (full header + `JsonElement Payload` + `JsonElement? ResultPayload` + `IReadOnlyList<ApprovalStageDetailDto> Stages` + `IReadOnlyList<ApprovalAttemptBriefDto> Attempts`)
   - `ApprovalLogItemDto` (`Id`, `SequenceNo`, `StageRefId`, `ReviewRefId`, `EventType`, `Action`, `ActorUserId`, `ActorPersonRefId`, `ActorName`, `OnBehalfOfPersonRefId`, `Comment`, `Data` (`JsonElement?`), `OccurredAtUtc`)

---

### Step 1.5 — Create Service Contracts (`Services/`)

1. **`Services/IApprovalService.cs`** — Public cross-module API for `Leave` and other business modules:
   ```csharp
   using System.Text.Json;
   using Villsource.BuzMag.Approval.Contracts.Dtos;

   namespace Villsource.BuzMag.Approval.Contracts.Services;

   public sealed record ApprovalSourceRef(
       string Source,
       string DocumentType,
       string DocumentNo,
       string? SourceDocumentRefId = null,
       string? SourceUrl = null);

   public sealed record ApprovalActors(
       string AnchorPersonRefId,
       string? AnchorUserId = null,
       string? InitiatorPersonRefId = null,
       string? InitiatorUserId = null);

   public sealed record SubmitApprovalRequest(
       string WorkflowDefinitionId,
       ApprovalSourceRef SourceRef,
       ApprovalActors Actors,
       JsonDocument Payload,
       string? Title = null);

   public sealed record SubmitApprovalResult(
       bool Succeeded,
       string? DocumentRefId,
       int? AttemptNo,
       string? WorkflowInstanceId,
       string? CorrelationId,
       string? ErrorCode = null,
       string? ErrorMessage = null)
   {
       public static SubmitApprovalResult Success(
           string documentRefId,
           int attemptNo,
           string workflowInstanceId,
           string correlationId) =>
           new(true, documentRefId, attemptNo, workflowInstanceId, correlationId);

       public static SubmitApprovalResult Failure(string errorCode, string errorMessage) =>
           new(false, null, null, null, null, errorCode, errorMessage);
   }

   public interface IApprovalService
   {
       Task<SubmitApprovalResult> SubmitAsync(
           SubmitApprovalRequest request,
           CancellationToken cancellationToken = default);

       Task<bool> CancelBySourceAsync(
           string source,
           string documentType,
           string documentNo,
           string? actorUserId = null,
           string? reason = null,
           CancellationToken cancellationToken = default);

       Task<ApprovalDocumentDetailDto?> GetBySourceAsync(
           string source,
           string documentType,
           string documentNo,
           CancellationToken cancellationToken = default);
   }
   ```

2. **`Services/IApproverResolverService.cs`** — Grouped approver resolution methods called by the 6 grouped Elsa activities (and stage escalation):
   ```csharp
   using Villsource.BuzMag.Approval.Contracts.Constants;
   using Villsource.BuzMag.Approval.Contracts.Dtos;

   namespace Villsource.BuzMag.Approval.Contracts.Services;

   public interface IApproverResolverService
   {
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
   }
   ```

3. **`Services/IApprovalRuntimeBridge.cs`** — Injected by all thin prime Elsa activities in `Villsource.BuzMag.Approval.Workflows`:
   - Define clean request/response records:
     - `ApprovalExecutionContextDto(string DocumentRefId, string Source, string DocumentType, string DocumentNo, string AnchorPersonRefId, string? AnchorUserId, string? InitiatorPersonRefId, string InitiatorUserId, bool IsOnBehalf)`
     - `OpenApprovalStageRequest(string WorkflowInstanceId, string StageName, string? Instructions, ApprovalStageMode Mode, int RequiredCount, decimal? RequiredPercent, IReadOnlyList<ApproverTargetDto>? Approvers, IReadOnlyList<string>? Actions, string? ActionMetadataJson, IReadOnlyList<string>? ShortCircuitActions, bool AllowWithdrawal, int? DueHours, string? BookmarkId)`
     - `OpenApprovalStageResult(string StageRefId, bool HasApprovers, int AssignedCount)`
     - `BindStageActionTriggerRequest(string WorkflowInstanceId, string Action, string? ActionMetadataJson, string BookmarkId)`
     - `ApprovalResumeStimulus(string OutcomeAction, bool IsCustomAction, string? ActorUserId, string? ActorPersonRefId, string? Comment, string? ActionInputJson, int ApprovedCount, int RejectedCount, string? AllReviewsJson)`
     - `EscalateStageRequest(string WorkflowInstanceId, IReadOnlyList<ApproverTargetDto> FallbackApprovers, string Reason)`
     - `CompleteApprovalDocumentRequest(string WorkflowInstanceId, string Outcome, string? Comment = null, string? ResultPayloadJson = null)`
   - Interface methods on `IApprovalRuntimeBridge`:
     - `Task<ApprovalExecutionContextDto?> GetExecutionContextAsync(string workflowInstanceId, CancellationToken cancellationToken = default)`
     - `Task<(bool Found, object? Value)> ReadPayloadFieldAsync(string workflowInstanceId, string path, PayloadValueType valueType, object? defaultValue = null, CancellationToken cancellationToken = default)`
     - `Task<OpenApprovalStageResult> OpenStageAsync(OpenApprovalStageRequest request, CancellationToken cancellationToken = default)`
     - `Task BindStageActionTriggerAsync(BindStageActionTriggerRequest request, CancellationToken cancellationToken = default)`
     - `Task SetDocumentStatusAsync(string workflowInstanceId, string businessStatus, string? stageName = null, bool notifySource = true, CancellationToken cancellationToken = default)`
     - `Task<bool> EscalateActiveStageAsync(EscalateStageRequest request, CancellationToken cancellationToken = default)`
     - `Task AppendSystemLogAsync(string workflowInstanceId, string action, string note, string? dataJson = null, CancellationToken cancellationToken = default)`
     - `Task SendNoticeAsync(string workflowInstanceId, NoticeRecipientKind recipientKind, IReadOnlyCollection<string>? customTargetUserIds, string title, string message, CancellationToken cancellationToken = default)`
     - `Task CompleteDocumentAsync(CompleteApprovalDocumentRequest request, CancellationToken cancellationToken = default)`
     - `Task HandleEngineTerminationSafetyNetAsync(string workflowInstanceId, bool isFaulted, bool isCancelled, string? reason = null, CancellationToken cancellationToken = default)`

---

### Step 1.6 — Create Integration Events (`Events/ApprovalIntegrationEvents.cs`)

Inspect `src/BuildingBlocks/Eventing.Abstractions/IIntegrationEvent.cs` first to match exact `IIntegrationEvent` base properties (`Guid Id`, `DateTime OccurredOnUtc`, `string? TenantId`, `string CorrelationId`, `string Source`).

Define:
1. `ApprovalReviewerAssignedIntegrationEvent` (includes `DocumentRefId`, `StageRefId`, `ReviewRefId`, `WorkflowInstanceId`, `DocumentSource`, `DocumentType`, `DocumentNo`, `ReviewerUserId`, `Title`, `Message`, `SourceUrl`)
2. `ApprovalStatusChangedIntegrationEvent` (includes `DocumentRefId`, `AttemptNo`, `WorkflowInstanceId`, `DocumentSource`, `DocumentType`, `DocumentNo`, `SourceDocumentRefId`, `StageName`, `BusinessStatus`, `ActorUserId`, `ActorPersonRefId`, `Comment`)
3. `ApprovalCompletedIntegrationEvent` (includes `DocumentRefId`, `AttemptNo`, `WorkflowInstanceId`, `DocumentSource`, `DocumentType`, `DocumentNo`, `SourceDocumentRefId`, `FinalOutcome`, `FinalStatus` (`ApprovalDocumentStatus`), `FinalActorUserId`, `FinalActorPersonRefId`, `FinalComment`, `string? ResultPayloadJson`)
4. `ApprovalNoticeRequestedIntegrationEvent` (includes `DocumentRefId`, `RecipientUserId`, `Title`, `Message`, `SourceUrl`)

---

### Step 1.7 — Create v1 CQRS Request & Response Contracts (`v1/`)

Check `src/BuildingBlocks/Shared/Persistence/IPagedQuery.cs` and `PagedResponse.cs` first to match the exact `IPagedQuery` property names (`PageNumber`, `PageSize`).

Define Mediator `IQuery<T>` and `ICommand<T>` records in `v1/`:
1. `ListMySubmittedApprovalsQuery(ApprovalSubmissionScope Scope = ApprovalSubmissionScope.Self, string? Source = null, string? DocumentType = null, ApprovalDocumentStatus? Status = null, string? Keyword = null, int PageNumber = 1, int PageSize = 20) : IQuery<PagedResponse<ApprovalDocumentSummaryDto>>, IPagedQuery`
2. `ListApprovalsSubmittedForMeQuery(string? Source = null, string? DocumentType = null, ApprovalDocumentStatus? Status = null, string? Keyword = null, int PageNumber = 1, int PageSize = 20) : IQuery<PagedResponse<ApprovalDocumentSummaryDto>>, IPagedQuery`
3. `ListApprovalInboxQuery(string? Source = null, string? DocumentType = null, string? Keyword = null, bool? OverdueOnly = null, int PageNumber = 1, int PageSize = 20) : IQuery<PagedResponse<ApprovalInboxItemDto>>, IPagedQuery`
4. `GetApprovalInboxCountQuery() : IQuery<ApprovalInboxCountDto>`
5. `GetApprovalDocumentDetailQuery(string DocumentRefId) : IQuery<ApprovalDocumentDetailDto>`
6. `GetApprovalBySourceQuery(string Source, string DocumentType, string DocumentNo) : IQuery<ApprovalDocumentDetailDto>`
7. `GetApprovalLogsQuery(string DocumentRefId) : IQuery<IReadOnlyList<ApprovalLogItemDto>>`
8. `GetAvailableApprovalActionsQuery(string DocumentRefId) : IQuery<AvailableApprovalActionsDto>`
9. `SubmitApprovalActionRequest(string Action, string? Comment = null, JsonElement? ActionInput = null, string? ReviewRefId = null)`
10. `SubmitApprovalActionCommand(string DocumentRefId, string Action, string? Comment = null, string? ActionInputJson = null, string? ReviewRefId = null) : ICommand<SubmitApprovalActionResponse>`
11. `SubmitApprovalActionResponse(bool Applied, string DocumentRefId, string ReviewRefId, string ActionTaken, bool IsCustomAction, bool StageCompleted, ApprovalDocumentStatus DocumentStatus, string? BusinessStatus, bool IsProcessCompleted, DateTimeOffset ActionedAtUtc)`
12. `AddApprovalCommentRequest(string Comment)` + `AddApprovalCommentCommand(string DocumentRefId, string Comment) : ICommand<ApprovalLogItemDto>`
13. `WithdrawApprovalDocumentRequest(string? Reason = null)` + `WithdrawApprovalDocumentCommand(string DocumentRefId, string? Reason = null) : ICommand<bool>`

---

## 4. Verification Commands (Must Pass with 0 Warnings, 0 Errors)

Run:
```powershell
dotnet build src/VillsourceModules/Elsa/Villsource.BuzMag.Elsa/Villsource.BuzMag.Elsa.csproj
dotnet build src/VillsourceModules/Approval/Villsource.BuzMag.Approval.Contracts/Villsource.BuzMag.Approval.Contracts.csproj
dotnet build src/Villsource.BuzMag.slnx
```
Fix every compiler or analyzer warning (`TreatWarningsAsErrors` is active) before proceeding to Step 5.

---

## 5. Mandatory Handoff Output File (`docs/plans/approval/handoffs/phase-1-output.md`)

Before ending your session, create `docs/plans/approval/handoffs/phase-1-output.md` containing:
1. **Build Status**: Exact exit code and confirmation of `0 Warning(s), 0 Error(s)` on `src/Villsource.BuzMag.slnx`.
2. **Created / Modified Files List**: Full relative paths of every file touched.
3. **Exact Exported Contract Inventory**:
   - Exact namespaces and type names of all Enums, Constants, Permissions (`ApprovalPermissions.All`), DTOs, Service Interfaces (`IApprovalService`, `IApproverResolverService`, `IApprovalRuntimeBridge`), Integration Events, and `v1` Commands/Queries.
   - Exact signature of `IWorkflowDispatchGateway.ResumeBookmarkAsync` in `Villsource.BuzMag.Elsa.Contracts`.
4. **Notes for Phase 2 Executor**: Any repo-specific nuances discovered (e.g., exact `FshPermission` or `IPagedQuery` signatures used).

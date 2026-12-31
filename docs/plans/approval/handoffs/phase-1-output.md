# Phase 1 Handoff Output — Elsa Bookmark Gateway & `Villsource.BuzMag.Approval.Contracts`

## 1. Build Status

- `dotnet build src/VillsourceModules/Elsa/Villsource.BuzMag.Elsa/Villsource.BuzMag.Elsa.csproj` (Debug): **Exit code 0 — 0 Warning(s), 0 Error(s)**.
- `dotnet build src/VillsourceModules/Approval/Villsource.BuzMag.Approval.Contracts/Villsource.BuzMag.Approval.Contracts.csproj` (Debug): **Exit code 0 — 0 Warning(s), 0 Error(s)**.
- `dotnet build src/Villsource.BuzMag.slnx -c Release`: **Exit code 0 — 0 Warning(s), 0 Error(s)** (all 86 projects).
  - *Note*: The Debug full-solution build hit MSB3026 file locks on `src/Host/Villsource.BuzMag.Api/bin/Debug/net10.0/*.dll` because `Villsource.BuzMag.Api` was actively running under JetBrains Rider's debugger (`Villsource.BuzMag.Api (88804)`). Verifying `src/Villsource.BuzMag.slnx` in `Release` confirmed 0 warnings and 0 errors across the entire solution without stopping the user's running debug session.

---

## 2. Created / Modified Files List

### Modified
- `src/VillsourceModules/Elsa/Villsource.BuzMag.Elsa.Contracts/Services/IWorkflowDispatchGateway.cs`
- `src/VillsourceModules/Elsa/Villsource.BuzMag.Elsa/Services/WorkflowDispatchGateway.cs`
- `src/Villsource.BuzMag.slnx`

### Created
- `src/VillsourceModules/Approval/Villsource.BuzMag.Approval.Contracts/Villsource.BuzMag.Approval.Contracts.csproj`
- `src/VillsourceModules/Approval/Villsource.BuzMag.Approval.Contracts/ApprovalContractsMarker.cs`
- `src/VillsourceModules/Approval/Villsource.BuzMag.Approval.Contracts/Authorization/ApprovalPermissions.cs`
- `src/VillsourceModules/Approval/Villsource.BuzMag.Approval.Contracts/Constants/ApprovalEnums.cs`
- `src/VillsourceModules/Approval/Villsource.BuzMag.Approval.Contracts/Constants/ApprovalBuiltInActions.cs`
- `src/VillsourceModules/Approval/Villsource.BuzMag.Approval.Contracts/Constants/ApprovalWorkflowInputKeys.cs`
- `src/VillsourceModules/Approval/Villsource.BuzMag.Approval.Contracts/Dtos/ApproverTargetDto.cs`
- `src/VillsourceModules/Approval/Villsource.BuzMag.Approval.Contracts/Dtos/ApprovalActionMetadataDtos.cs`
- `src/VillsourceModules/Approval/Villsource.BuzMag.Approval.Contracts/Dtos/ApprovalDocumentDtos.cs`
- `src/VillsourceModules/Approval/Villsource.BuzMag.Approval.Contracts/Services/IApprovalService.cs`
- `src/VillsourceModules/Approval/Villsource.BuzMag.Approval.Contracts/Services/IApproverResolverService.cs`
- `src/VillsourceModules/Approval/Villsource.BuzMag.Approval.Contracts/Services/IApprovalRuntimeBridge.cs`
- `src/VillsourceModules/Approval/Villsource.BuzMag.Approval.Contracts/Events/ApprovalIntegrationEvents.cs`
- `src/VillsourceModules/Approval/Villsource.BuzMag.Approval.Contracts/v1/ApprovalContracts.cs`

---

## 3. Exact Exported Contract Inventory

### `Villsource.BuzMag.Elsa.Contracts.Services`
- `DispatchWorkflowRequest(string WorkflowDefinitionId, string CorrelationId, IReadOnlyDictionary<string, object?> Input, string? PreferredInstanceId = null)`
- `DispatchWorkflowResult(bool Succeeded, string? WorkflowInstanceId, int? WorkflowVersion, string? ErrorMessage = null)`
- `ResumeWorkflowBookmarkRequest(string WorkflowInstanceId, string BookmarkId, IReadOnlyDictionary<string, object?>? Input = null)`
- `ResumeWorkflowBookmarkResult(bool Succeeded, bool BookmarkFound, string? ErrorMessage = null)`
  - Static factories: `Success()`, `NotFound(string? message = null)`, `Failure(string errorMessage)`
- `IWorkflowDispatchGateway`:
  - `Task<DispatchWorkflowResult> DispatchLatestPublishedAsync(DispatchWorkflowRequest request, CancellationToken cancellationToken = default)`
  - `Task<ResumeWorkflowBookmarkResult> ResumeBookmarkAsync(ResumeWorkflowBookmarkRequest request, CancellationToken cancellationToken = default)`
  - `Task<bool> CancelWorkflowInstanceAsync(string workflowInstanceId, CancellationToken cancellationToken = default)`

### `Villsource.BuzMag.Approval.Contracts`
- `ApprovalContractsMarker` (`public abstract partial class`)

### `Villsource.BuzMag.Approval.Contracts.Authorization`
- `ApprovalPermissions`:
  - `Documents`: `Resource = "Approvals.Documents"`, `View`, `Withdraw`
  - `Inbox`: `Resource = "Approvals.Inbox"`, `View`
  - `Actions`: `Resource = "Approvals.Actions"`, `View`, `Execute`
  - `Comments`: `Resource = "Approvals.Comments"`, `Create`
  - `All` (`IReadOnlyList<FshPermission>`): 6 permissions, all `IsBasic: true`

### `Villsource.BuzMag.Approval.Contracts.Constants`
- Enums (`ApprovalEnums.cs`):
  - `ApprovalDocumentStatus`: `Submitted`, `InReview`, `Approved`, `Rejected`, `Returned`, `Withdrawn`, `Cancelled`, `Faulted`
  - `ApprovalStageMode`: `Single`, `FirstResponder`, `ParallelAll`, `ParallelQuorum`, `ParallelPercent`, `ParallelCollectAll`
  - `ApprovalStageStatus`: `Pending`, `Completed`, `Cancelled`, `Expired`
  - `ApprovalReviewStatus`: `Pending`, `Reviewed`, `Superseded`, `Reassigned`, `Expired`, `Cancelled`
  - `ApprovalLogEventType`: `Submitted`, `StageOpened`, `ReviewerAssigned`, `Commented`, `ActionTaken`, `StatusChanged`, `Escalated`, `Withdrawn`, `Cancelled`, `Completed`, `AutoDecision`, `Faulted`
  - `ApprovalSubmissionScope`: `Self`, `OnBehalfOfOthers`, `All`
  - `DirectApproverKind`: `User`, `Person`, `Position`
  - `ApprovalSubjectKind`: `Anchor`, `Initiator`
  - `ManagerApproverKind`: `EffectiveManager`, `DirectManager`, `DottedLineManager`
  - `OrgUnitApproverScope`: `SubjectOrgUnit`, `AncestorOrgUnit`, `SpecificOrgUnit`
  - `ReportingChainMode`: `AnyInReportingLine`, `MinJobGrade`
  - `NoticeRecipientKind`: `Anchor`, `Initiator`, `Both`, `SpecificTargets`
  - `PayloadValueType`: `String`, `Decimal`, `Int`, `Bool`, `Date`, `Json`
- `ApprovalBuiltInActions`: `Approve`, `Reject`, `Return`, `Withdraw`, `Acknowledge`, `IsBuiltIn(string)`, `NormalizeActionKey(string)`
- `ApprovalWorkflowInputKeys`: `DocumentRefId`, `Source`, `DocumentType`, `DocumentNo`, `AnchorPersonRefId`, `InitiatorPersonRefId`, `IsOnBehalf`, `Payload`, `ResumeStimulus`

### `Villsource.BuzMag.Approval.Contracts.Dtos`
- `ApproverTargetDto`
- `ApprovalActionDefinitionDto`
- `AvailableApprovalActionsDto`
- `ApprovalDocumentSummaryDto`
- `ApprovalInboxItemDto`
- `ApprovalInboxCountDto`
- `ApprovalReviewItemDto`
- `ApprovalStageDetailDto`
- `ApprovalAttemptBriefDto`
- `ApprovalDocumentDetailDto`
- `ApprovalLogItemDto`

### `Villsource.BuzMag.Approval.Contracts.Services`
- `ApprovalSourceRef`, `ApprovalActors`, `SubmitApprovalRequest`, `SubmitApprovalResult`, `IApprovalService`
  - `SubmitAsync`, `CancelBySourceAsync`, `GetBySourceAsync`
- `IApproverResolverService`
  - `ResolveDirectAsync`, `ResolveDocumentActorAsync`, `ResolveManagerAsync`, `ResolveOrgUnitAsync`, `ResolveReportingChainAsync`, `ResolveByAuthorityLimitAsync`, `MergeAndDeduplicate`
- `ApprovalExecutionContextDto`, `OpenApprovalStageRequest`, `OpenApprovalStageResult`, `BindStageActionTriggerRequest`, `ApprovalResumeStimulus`, `EscalateStageRequest`, `CompleteApprovalDocumentRequest`, `IApprovalRuntimeBridge`
  - `GetExecutionContextAsync`, `ReadPayloadFieldAsync`, `OpenStageAsync`, `BindStageActionTriggerAsync`, `SetDocumentStatusAsync`, `EscalateActiveStageAsync`, `AppendSystemLogAsync`, `SendNoticeAsync`, `CompleteDocumentAsync`, `HandleEngineTerminationSafetyNetAsync`

### `Villsource.BuzMag.Approval.Contracts.Events`
- `ApprovalReviewerAssignedIntegrationEvent : IIntegrationEvent`
- `ApprovalStatusChangedIntegrationEvent : IIntegrationEvent`
- `ApprovalCompletedIntegrationEvent : IIntegrationEvent`
- `ApprovalNoticeRequestedIntegrationEvent : IIntegrationEvent`

### `Villsource.BuzMag.Approval.Contracts.v1`
- `ListMySubmittedApprovalsQuery : IQuery<PagedResponse<ApprovalDocumentSummaryDto>>, IPagedQuery`
- `ListApprovalsSubmittedForMeQuery : IQuery<PagedResponse<ApprovalDocumentSummaryDto>>, IPagedQuery`
- `ListApprovalInboxQuery : IQuery<PagedResponse<ApprovalInboxItemDto>>, IPagedQuery`
- `GetApprovalInboxCountQuery : IQuery<ApprovalInboxCountDto>`
- `GetApprovalDocumentDetailQuery : IQuery<ApprovalDocumentDetailDto>`
- `GetApprovalBySourceQuery : IQuery<ApprovalDocumentDetailDto>`
- `GetApprovalLogsQuery : IQuery<IReadOnlyList<ApprovalLogItemDto>>`
- `GetAvailableApprovalActionsQuery : IQuery<AvailableApprovalActionsDto>`
- `SubmitApprovalActionRequest`, `SubmitApprovalActionCommand : ICommand<SubmitApprovalActionResponse>`, `SubmitApprovalActionResponse`
- `AddApprovalCommentRequest`, `AddApprovalCommentCommand : ICommand<ApprovalLogItemDto>`
- `WithdrawApprovalDocumentRequest`, `WithdrawApprovalDocumentCommand : ICommand<bool>`

---

## 4. Notes for Phase 2 Executor

1. **Elsa 3.9+ / 3.11 Bookmark Resumer API**: `IBookmarkResumer` is marked obsolete (`CS0618`) in the installed Elsa runtime package (`Use IWorkflowResumer instead.`). `WorkflowDispatchGateway` injects `IBookmarkStore` + `IWorkflowResumer`. `IWorkflowResumer.ResumeAsync(BookmarkFilter, ResumeBookmarkOptions, CancellationToken)` returns `Task<IEnumerable<RunWorkflowInstanceResponse>>` (not `ResumeBookmarkResult`), so `ResumeBookmarkAsync` checks `results.Any()`.
2. **`FshPermission` Constructor**: Defined in `FSH.Framework.Shared.Constants` (`src/BuildingBlocks/Shared/Identity/PermissionConstants.cs`) as `public record FshPermission(string Description, string Action, string Resource, bool IsBasic = false, bool IsRoot = false)`. `Name` formats as `$"Permissions.{Resource}.{Action}"`.
3. **`IPagedQuery` Contract**: Defined in `FSH.Framework.Shared.Persistence` (`src/BuildingBlocks/Shared/Persistence/IPagedQuery.cs`) with mutable nullable properties: `int? PageNumber { get; set; }`, `int? PageSize { get; set; }`, `string? Sort { get; set; }`. The three paged queries in `ApprovalContracts.cs` are `sealed record` types declaring those exact `{ get; set; } = ...` properties initialized from optional constructor parameters, supporting positional, named, and object-initializer usage.
4. **Analyzer Rules (`TreatWarningsAsErrors`)**:
   - `S2094` forbids empty sealed classes; `ApprovalContractsMarker` uses `public abstract partial class ApprovalContractsMarker;` matching `LeaveContractsMarker`.
   - `CA1720` flags enum members `Single`, `String`, `Decimal`, `Int`; targeted `[SuppressMessage("Naming", "CA1720:...")]` attributes are applied on `ApprovalStageMode` and `PayloadValueType` so the contract member names remain exact.
5. **Project Purity**: `Villsource.BuzMag.Approval.Contracts.csproj` references only `Mediator.Abstractions`, `Eventing.Abstractions`, and `Shared` (zero EF Core, zero Elsa dependency).

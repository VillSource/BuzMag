# Phase 6 Handoff Output — `Notifications` & `Leave` Cutover and Legacy `Workflows` Removal

## 1. Final Solution Build & `MigrationHelper` Status

- `dotnet build src/Villsource.BuzMag.slnx` (Debug, full solution): **Exit code 0 — `0 Warning(s)`, `0 Error(s)`** (`Time Elapsed 00:01:29.48`).
- `dotnet run --file src/MigrationHelper.cs -- --list`: **Exit code 0** — lists `ApprovalDbContext` (`Approval`) cleanly and no longer lists `WorkflowsDbContext` (19 contexts total).
- Legacy reference scan across `src/` (excluding `bin`, `obj`, `.sonarqube`, `.idea`, `TestResults`): **0 remaining matches** for `Villsource.BuzMag.Workflows`.
- No new test projects were created; only the existing `NotificationsEndpointTests.cs` test was updated per Phase 6 policy.

---

## 2. Cutover Summary

### 2.1 `Modules.Notifications` & `Integration.Tests`
- **Modified** `src/Modules/Notifications/Modules.Notifications/Modules.Notifications.csproj`: replaced `Villsource.BuzMag.Workflows.Contracts` reference with `Villsource.BuzMag.Approval.Contracts`.
- **Deleted** `src/Modules/Notifications/Modules.Notifications/IntegrationEventHandlers/UserActionWorkflowWaitedHandler.cs`.
- **Created** `src/Modules/Notifications/Modules.Notifications/IntegrationEventHandlers/ApprovalNotificationHandlers.cs`:
  - `ApprovalReviewerAssignedHandler : IIntegrationEventHandler<ApprovalReviewerAssignedIntegrationEvent>`: enforces tenant match, derives deterministic SHA-256 `inboxId` (`approval.review:{TenantId}:{Id:D}`), creates `Notification` with `type: "approval.review"` and metadata `{ documentRefId, stageRefId, reviewRefId, workflowInstanceId }`, persists idempotently (handling concurrent `DbUpdateException`), and pushes SignalR `NotificationCreated` to `user:{UserId}`.
  - `ApprovalNoticeRequestedHandler : IIntegrationEventHandler<ApprovalNoticeRequestedIntegrationEvent>`: enforces tenant match, derives deterministic SHA-256 `inboxId` (`approval.notice:{TenantId}:{Id:D}`), creates `Notification` with `type: "approval.notice"` and metadata `{ documentRefId }`, persists idempotently, and pushes SignalR `NotificationCreated` to `user:{UserId}`.
  - Shared internal `ApprovalNotificationPersistenceHelper.SaveAndPushAsync` keeps both handlers concise and consistent.
  - Both handlers are auto-discovered by `NotificationsModule`'s existing `AddIntegrationEventHandlers(typeof(NotificationsModule).Assembly)` registration.
- **Modified** `src/Tests/Integration.Tests/Tests/Notifications/NotificationsEndpointTests.cs`: switched `using` to `Villsource.BuzMag.Approval.Contracts.Events` and updated `Concurrent_workflow_redelivery_creates_one_inbox_item_with_public_references` to publish `ApprovalReviewerAssignedIntegrationEvent` and assert `documentRefId`, `stageRefId`, `reviewRefId`, and `workflowInstanceId` on `MetadataJson`. (`Integration.Tests.csproj` had no `Workflows.Contracts` reference and resolves `Approval.Contracts` transitively via `Villsource.BuzMag.Api`.)

### 2.2 `Villsource.BuzMag.Leave`
- **Modified** `src/VillsourceModules/Leave/Villsource.BuzMag.Leave/Villsource.BuzMag.Leave.csproj`: replaced `Villsource.BuzMag.Workflows.Contracts` reference with `Villsource.BuzMag.Approval.Contracts`.
- **Modified** `src/VillsourceModules/Leave/Villsource.BuzMag.Leave/LeaveModule.cs`: replaced `AddWorkflowStatusConsumer<LeaveRequestWorkflowStatusHandler>(...)` with `builder.Services.AddScoped<IIntegrationEventHandler<ApprovalCompletedIntegrationEvent>, LeaveRequestWorkflowStatusHandler>();` (preserving `HolidayWorkConfirmedIntegrationEventHandler` with no duplicate registration).
- **Modified** `src/VillsourceModules/Leave/Villsource.BuzMag.Leave/Features/v1/Requests/Workflow/SubmitLeaveRequestCommandHandler.cs`:
  - Replaced `IWorkflowExecutionService` with `IApprovalService` and removed `BuildWorkflowInputMap` / `WorkflowTaskContextKeys`.
  - Serializes `LeaveWorkflowInputPayload` into `using JsonDocument payloadDoc` and calls `approvalService.SubmitAsync(new SubmitApprovalRequest(...))` with `ApprovalSourceRef` (`Source`, `DocumentType`, `DocumentNo`, `SourceDocumentRefId`, `SourceUrl`), `ApprovalActors` (`AnchorPersonRefId`, `InitiatorPersonRefId`, `InitiatorUserId`), `Payload`, and `Title`.
  - Calls `execution.MarkDispatched(dispatchResult.WorkflowInstanceId, 1)` and returns `dispatchResult.CorrelationId ?? correlationId` on `LeaveSubmissionResultDto` (passing `WorkflowVersion: 1` since `SubmitApprovalResult` does not carry a workflow version).
  - Preserves existing balance reservation, failed-dispatch compensation, and persistence-failure rollback (`approvalService.CancelBySourceAsync(..., "Persistence rollback", CancellationToken.None)`).
- **Modified** `src/VillsourceModules/Leave/Villsource.BuzMag.Leave/Features/v1/Requests/Workflow/CancelLeaveRequestCommandHandler.cs`: replaced optional `IWorkflowExecutionService?` with `IApprovalService? approvalService = null` and invokes `approvalService.CancelBySourceAsync(...)`.
- **Replaced** `src/VillsourceModules/Leave/Villsource.BuzMag.Leave/Events/LeaveRequestWorkflowStatusHandler.cs`:
  - Now implements `IIntegrationEventHandler<ApprovalCompletedIntegrationEvent>`.
  - Early-filters by `DocumentSource == LeaveModuleConstants.ModuleName` and `DocumentType == LeaveModuleConstants.LeaveRequestDocumentTypeCode`.
  - Resolves `leaveRequestRefId` via fast `SourceDocumentRefId` lookup first, with fallbacks to `WorkflowInstanceId` and `DocumentNo`, guarding against stale callbacks by matching `LeaveWorkflowExecutions` on `WorkflowInstanceId` (avoiding cross-system attempt counter mismatch) and verifying no newer `AttemptNumber` exists.
  - Dispatches `ApprovalDocumentStatus.Approved` → `ApproveLeaveRequestCommand`, `Rejected` → `RejectLeaveRequestCommand`, `Returned` → `ReturnLeaveRequestCommand`, and `Withdrawn` / `Cancelled` / `Faulted` → `CancelLeaveRequestCommand` with `actorId = FinalActorUserId ?? FinalActorPersonRefId` and `reason = FinalComment`.

### 2.3 Legacy `Workflows` Removal
- **Modified** `src/Host/Villsource.BuzMag.Api/Villsource.BuzMag.Api.csproj` & `Program.cs`: removed `Workflows.Contracts` / `Workflows` project references, Mediator markers (`WorkflowsContractsMarker`, `WorkflowsModule`), and `moduleAssemblies` entry.
- **Modified** `src/Host/Villsource.BuzMag.DbMigrator/Villsource.BuzMag.DbMigrator.csproj` & `Program.cs`: removed `Workflows.Contracts` / `Workflows` project references, Mediator markers, and `moduleAssemblies` entry.
- **Modified** `src/Host/Villsource.BuzMag.Migrations.PostgreSQL/Villsource.BuzMag.Migrations.PostgreSQL.csproj`: removed `Villsource.BuzMag.Workflows` project reference.
- **Modified** `src/Villsource.BuzMag.slnx`: removed `<Folder Name="/VillsourceModules/Workflows/">` entries.
- **Deleted** `src/Host/Villsource.BuzMag.Migrations.PostgreSQL/Workflows/`.
- **Deleted** `src/VillsourceModules/Workflows/`.

---

## 3. End-to-End Integration Quick Reference for Future Business Modules

Any future module (`Purchase`, `Expense`, `TimeAttendance`, `People`, etc.) integrates with Approvals by referencing **only** `Villsource.BuzMag.Approval.Contracts` (never `Villsource.BuzMag.Approval`):

1. **Submit a document for approval (`IApprovalService.SubmitAsync`)**:
   - Build a `JsonDocument` payload and pass `new SubmitApprovalRequest(workflowDefinitionId, new ApprovalSourceRef(source, documentType, documentNo, sourceDocumentRefId, sourceUrl), new ApprovalActors(anchorPersonRefId, anchorUserId, initiatorPersonRefId, initiatorUserId), payloadDoc, title)`.
   - Persist the returned `WorkflowInstanceId` / `CorrelationId` on the source document (and compensate with `CancelBySourceAsync` if local persistence fails).
2. **Cancel an active approval (`IApprovalService.CancelBySourceAsync`)**:
   - Safe and idempotent to call whenever the source document is cancelled directly; returns `false` if the approval document is already terminal.
3. **React to completion (`IIntegrationEventHandler<ApprovalCompletedIntegrationEvent>`)**:
   - Register via `services.AddScoped<IIntegrationEventHandler<ApprovalCompletedIntegrationEvent>, YourHandler>()` (or `AddIntegrationEventHandlers` assembly scan).
   - Guard first on `DocumentSource` and `DocumentType`.
   - Resolve the source record by `SourceDocumentRefId` (with stale-attempt guard on `WorkflowInstanceId`), then branch on `FinalStatus` (`Approved`, `Rejected`, `Returned`, `Withdrawn`, `Cancelled`, `Faulted`) using `FinalActorUserId ?? FinalActorPersonRefId` and `FinalComment`.
4. **Optional intermediate progress (`IIntegrationEventHandler<ApprovalStatusChangedIntegrationEvent>`)**:
   - Subscribe when the module needs live `BusinessStatus` / `StageName` mirroring on its own tables between stages.
5. **Notifications**:
   - Handled centrally by `Modules.Notifications` via `ApprovalReviewerAssignedIntegrationEvent` and `ApprovalNoticeRequestedIntegrationEvent` — business modules do not need to emit reviewer or notice notifications manually.

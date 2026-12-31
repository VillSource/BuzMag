# Phase 6 of 6 — `Notifications` & `Leave` Cutover to `Approval.Contracts` and Legacy `Workflows` Removal

> **Execution Session Guide**
> - **Recommended Model & Effort**: **Gemini Helium (`High` effort)** *(Alternative: `Gemini Neon (Medium)`)*
> - **Why**: Phase 6 performs a clean cross-module cutover (`Notifications` and `Leave` switch from legacy `Workflows.Contracts` to `Approval.Contracts`) and deletes the retired `src/VillsourceModules/Workflows` module across the solution. Every single file touching legacy `Workflows` is pre-audited below so **Helium (`High`)** can execute the cutover cleanly without broad exploration.
> - **Prior Phase Handoff Inputs**: **Read `docs/plans/approval/handoffs/phase-1-output.md`, `docs/plans/approval/handoffs/phase-3-output.md`, AND `docs/plans/approval/handoffs/phase-5-output.md` FIRST** to verify exact `IApprovalService` and `Approval.Contracts.Events` record signatures.
> - **Required Handoff Output**: Must write `docs/plans/approval/handoffs/phase-6-output.md` summarizing the completed Approval Module rollout.
> - **Testing Policy**: **Do NOT write new test projects.** Only update the one existing reference in `src/Tests/Integration.Tests/Tests/Notifications/NotificationsEndpointTests.cs` so the entire `src/Villsource.BuzMag.slnx` solution compiles with `0 Warning(s), 0 Error(s)`.

---

## 1. System & Architecture Overview (Read First)

You are implementing **Phase 6 of 6** (Final Cutover & Cleanup) of the **Approval Module** (`src/VillsourceModules/Approval`) in the **Villsource BuzMag** modular monolith (.NET 10, EF Core 10, PostgreSQL, Finbuckle Multitenancy, Mediator 3.x, Elsa 3.11.3, FullStackHero architecture).

### 1.1 Why Legacy `src/VillsourceModules/Workflows` Is Being Removed
The old `src/VillsourceModules/Workflows` module had a flawed design (coupling UI buttons directly to transient Elsa bookmarks, lacking reviewer permission enforcement, lacking transaction logs for Elsa retention survival, and using broken in-process event routing). Phases 1–5 built the replacement **`src/VillsourceModules/Approval`** (`Approval.Contracts`, `Approval`, `Approval.Workflows`).

In Phase 6, we:
1. Switch **`Modules.Notifications`** from `Workflows.Contracts` (`UserActionWorkflowWaited`) to `Approval.Contracts` (`ApprovalReviewerAssignedIntegrationEvent` and `ApprovalNoticeRequestedIntegrationEvent`).
2. Switch **`Villsource.BuzMag.Leave`** from `Workflows.Contracts` (`IWorkflowExecutionService` / `IWorkflowStatusUpdatedConsumer`) to `Approval.Contracts` (`IApprovalService` submitting `JsonDocument` payload + standard `IIntegrationEventHandler<ApprovalCompletedIntegrationEvent>` & `IIntegrationEventHandler<ApprovalStatusChangedIntegrationEvent>`).
3. Remove all references to `Villsource.BuzMag.Workflows` and `Villsource.BuzMag.Workflows.Contracts` from `Api`, `DbMigrator`, `Migrations.PostgreSQL`, `Integration.Tests`, and `Villsource.BuzMag.slnx`, and delete `src/VillsourceModules/Workflows/`.

### 1.2 Non-Negotiable FSH Golden Rules
1. **Module Boundaries**: `Leave` and `Notifications` may reference **only** `Villsource.BuzMag.Approval.Contracts` — never `Villsource.BuzMag.Approval` runtime!
2. **Do NOT modify `src/BuildingBlocks`**.
3. **TreatWarningsAsErrors is ON**: `0 Warning(s), 0 Error(s)` across `dotnet build src/Villsource.BuzMag.slnx`.

---

## 2. Complete Pre-Audited Inventory of Legacy `Workflows` References

Every file in `src/` outside `src/VillsourceModules/Workflows/` that currently references `Villsource.BuzMag.Workflows`:

1. `src/Modules/Notifications/Modules.Notifications/Modules.Notifications.csproj`
2. `src/Modules/Notifications/Modules.Notifications/IntegrationEventHandlers/UserActionWorkflowWaitedHandler.cs`
3. `src/Tests/Integration.Tests/Tests/Notifications/NotificationsEndpointTests.cs` (line 13 & test `Concurrent_workflow_redelivery_creates_one_inbox_item_with_public_references`)
4. `src/VillsourceModules/Leave/Villsource.BuzMag.Leave/Villsource.BuzMag.Leave.csproj`
5. `src/VillsourceModules/Leave/Villsource.BuzMag.Leave/LeaveModule.cs`
6. `src/VillsourceModules/Leave/Villsource.BuzMag.Leave/Features/v1/Requests/Workflow/SubmitLeaveRequestCommandHandler.cs`
7. `src/VillsourceModules/Leave/Villsource.BuzMag.Leave/Features/v1/Requests/Workflow/CancelLeaveRequestCommandHandler.cs`
8. `src/VillsourceModules/Leave/Villsource.BuzMag.Leave/Events/LeaveRequestWorkflowStatusHandler.cs`
9. `src/Host/Villsource.BuzMag.Api/Villsource.BuzMag.Api.csproj` & `Program.cs`
10. `src/Host/Villsource.BuzMag.DbMigrator/Villsource.BuzMag.DbMigrator.csproj` & `Program.cs`
11. `src/Host/Villsource.BuzMag.Migrations.PostgreSQL/Villsource.BuzMag.Migrations.PostgreSQL.csproj` & `src/Host/Villsource.BuzMag.Migrations.PostgreSQL/Workflows/`
12. `src/Villsource.BuzMag.slnx`

---

## 3. Detailed Step-by-Step Implementation Instructions

### Step 6.1 — Cut Over `Modules.Notifications` & Update `NotificationsEndpointTests.cs`

1. Read `src/Modules/Notifications/Modules.Notifications/Modules.Notifications.csproj` and `IntegrationEventHandlers/UserActionWorkflowWaitedHandler.cs`.
2. In `Modules.Notifications.csproj`:
   - Replace `<ProjectReference Include="..\..\..\VillsourceModules\Workflows\Villsource.BuzMag.Workflows.Contracts\Villsource.BuzMag.Workflows.Contracts.csproj" />` with `<ProjectReference Include="..\..\..\VillsourceModules\Approval\Villsource.BuzMag.Approval.Contracts\Villsource.BuzMag.Approval.Contracts.csproj" />`.
3. Delete `UserActionWorkflowWaitedHandler.cs` and create `IntegrationEventHandlers/ApprovalNotificationHandlers.cs`:
   - **`ApprovalReviewerAssignedHandler : IIntegrationEventHandler<ApprovalReviewerAssignedIntegrationEvent>`**:
     - Preserves the exact tenant mismatch guard, deterministic SHA-256 derived `inboxId` (`$"approval.review:{@event.TenantId}:{@event.Id:D}"`), idempotent `DbUpdateException` catch, `Notification.Create(@event.ReviewerUserId, "approval.review", @event.Title, @event.Message, @event.SourceUrl, @event.Source, new { documentRefId = @event.DocumentRefId, stageRefId = @event.StageRefId, reviewRefId = @event.ReviewRefId, workflowInstanceId = @event.WorkflowInstanceId })`, and SignalR `hub.Clients.Group($"user:{item.UserId}").SendAsync("NotificationCreated", ...)` pattern!
   - **`ApprovalNoticeRequestedHandler : IIntegrationEventHandler<ApprovalNoticeRequestedIntegrationEvent>`**:
     - Creates in-app notification (`type: "approval.notice"`) and pushes SignalR `NotificationCreated` to `@event.RecipientUserId`.
   - *(Note: `NotificationsModule.cs` already calls `builder.Services.AddIntegrationEventHandlers(typeof(NotificationsModule).Assembly);`, so both handlers auto-register!)*
4. Update `src/Tests/Integration.Tests/Tests/Notifications/NotificationsEndpointTests.cs`:
   - Ensure `Integration.Tests.csproj` references `Villsource.BuzMag.Approval.Contracts` (check `src/Tests/Integration.Tests/Integration.Tests.csproj` and replace any `Workflows.Contracts` reference if present).
   - Update `using Villsource.BuzMag.Workflows.Contracts.Events;` → `using Villsource.BuzMag.Approval.Contracts.Events;`.
   - Update `Concurrent_workflow_redelivery_creates_one_inbox_item_with_public_references` to publish `ApprovalReviewerAssignedIntegrationEvent` and assert `documentRefId` and `reviewRefId` on `MetadataJson`.

---

### Step 6.2 — Cut Over `Villsource.BuzMag.Leave` to `IApprovalService` & `Approval.Contracts.Events`

Read these 4 files in `src/VillsourceModules/Leave/Villsource.BuzMag.Leave/` first:
- `Villsource.BuzMag.Leave.csproj`
- `LeaveModule.cs`
- `Features/v1/Requests/Workflow/SubmitLeaveRequestCommandHandler.cs`
- `Features/v1/Requests/Workflow/CancelLeaveRequestCommandHandler.cs`
- `Events/LeaveRequestWorkflowStatusHandler.cs`

Apply the cutover:
1. **`Villsource.BuzMag.Leave.csproj`**:
   - Replace `Villsource.BuzMag.Workflows.Contracts` project reference with `..\..\Approval\Villsource.BuzMag.Approval.Contracts\Villsource.BuzMag.Approval.Contracts.csproj`.
2. **`SubmitLeaveRequestCommandHandler.cs`**:
   - Inject `IApprovalService approvalService` instead of `IWorkflowExecutionService workflowExecutionService` (remove `using Villsource.BuzMag.Workflows.Contracts.*`).
   - Serialize `LeaveWorkflowInputPayload payload` directly to `using JsonDocument payloadDoc = JsonSerializer.SerializeToDocument(payload, PayloadSerializerOptions);`.
   - Call `approvalService.SubmitAsync(...)`:
     ```csharp
     dispatchResult = await approvalService.SubmitAsync(
         new SubmitApprovalRequest(
             WorkflowDefinitionId: binding.WorkflowDefinitionId,
             SourceRef: new ApprovalSourceRef(
                 Source: LeaveModuleConstants.ModuleName,
                 DocumentType: LeaveModuleConstants.LeaveRequestDocumentTypeCode,
                 DocumentNo: documentKey,
                 SourceDocumentRefId: request.ReferenceId,
                 SourceUrl: $"/leave/requests/{request.ReferenceId}"),
             Actors: new ApprovalActors(
                 AnchorPersonRefId: anchor,
                 InitiatorPersonRefId: initiator,
                 InitiatorUserId: command.ActorId ?? ((IAuditableEntity)request).CreatedBy),
             Payload: payloadDoc,
             Title: $"{leaveType.Name} · {documentKey}"),
         cancellationToken).ConfigureAwait(false);
     ```
   - Keep `Leave`'s existing balance reservation & compensating rollback logic intact! On persistence failure compensation (`catch` after `SubmitAsync`), call `approvalService.CancelBySourceAsync(LeaveModuleConstants.ModuleName, LeaveModuleConstants.LeaveRequestDocumentTypeCode, documentKey, command.ActorId, "Persistence rollback", CancellationToken.None)`.
3. **`CancelLeaveRequestCommandHandler.cs`**:
   - Replace `IWorkflowExecutionService?` with `IApprovalService? approvalService = null`.
   - Replace `workflowExecutionService.CancelWorkflowAsync(...)` with `await approvalService.CancelBySourceAsync(LeaveModuleConstants.ModuleName, LeaveModuleConstants.LeaveRequestDocumentTypeCode, !string.IsNullOrWhiteSpace(request.RequestNo) ? request.RequestNo.Trim() : request.ReferenceId, command.ActorId, command.Reason, cancellationToken).ConfigureAwait(false);`.
4. **`LeaveRequestWorkflowStatusHandler.cs` & `LeaveModule.cs`**:
   - Update `LeaveRequestWorkflowStatusHandler` to implement `IIntegrationEventHandler<ApprovalCompletedIntegrationEvent>` (and optionally `IIntegrationEventHandler<ApprovalStatusChangedIntegrationEvent>`):
     - Filter first: if `!string.Equals(@event.DocumentSource, LeaveModuleConstants.ModuleName, StringComparison.OrdinalIgnoreCase) || !string.Equals(@event.DocumentType, LeaveModuleConstants.LeaveRequestDocumentTypeCode, StringComparison.OrdinalIgnoreCase)` → `return;` immediately!
     - Resolve `leaveRequestRefId` cleanly using `@event.SourceDocumentRefId` first (fast direct NanoId!), falling back to `WorkflowInstanceId` / `DocumentNo`, while keeping `Leave`'s existing latest-attempt guard on `LeaveWorkflowExecutions`!
     - Route `Approved` → `ApproveLeaveRequestCommand`, `Rejected` → `RejectLeaveRequestCommand`, `Returned` → `ReturnLeaveRequestCommand`, `Withdrawn` / `Cancelled` / `Faulted` → `CancelLeaveRequestCommand` (pass `@event.FinalActorUserId ?? @event.FinalActorPersonRefId` and `@event.FinalComment`).
   - In `LeaveModule.cs`: replace `builder.Services.AddWorkflowStatusConsumer<LeaveRequestWorkflowStatusHandler>(...)` with standard FSH `builder.Services.AddScoped<IIntegrationEventHandler<ApprovalCompletedIntegrationEvent>, LeaveRequestWorkflowStatusHandler>();` (or `builder.Services.AddIntegrationEventHandlers(typeof(LeaveModule).Assembly);` — ensure `HolidayWorkConfirmedIntegrationEventHandler` isn't double-registered if switching to assembly scan!).

---

### Step 6.3 — Remove Legacy `src/VillsourceModules/Workflows` Everywhere

1. **`src/Host/Villsource.BuzMag.Api/Program.cs` & `Villsource.BuzMag.Api.csproj`**:
   - Remove `WorkflowsContractsMarker` and `WorkflowsModule` from `AddMediator` `o.Assemblies` and `moduleAssemblies`.
   - Remove `Villsource.BuzMag.Workflows.Contracts` and `Villsource.BuzMag.Workflows` `<ProjectReference>` entries from `Villsource.BuzMag.Api.csproj`.
2. **`src/Host/Villsource.BuzMag.DbMigrator/Program.cs` & `Villsource.BuzMag.DbMigrator.csproj`**:
   - Remove `WorkflowsContractsMarker` and `WorkflowsModule` from `AddMediator` `o.Assemblies` and `moduleAssemblies`.
   - Remove `Villsource.BuzMag.Workflows.Contracts` and `Villsource.BuzMag.Workflows` `<ProjectReference>` entries from `Villsource.BuzMag.DbMigrator.csproj`.
3. **`src/Host/Villsource.BuzMag.Migrations.PostgreSQL/`**:
   - Remove `Villsource.BuzMag.Workflows` `<ProjectReference>` from `Villsource.BuzMag.Migrations.PostgreSQL.csproj`.
   - Delete folder `src/Host/Villsource.BuzMag.Migrations.PostgreSQL/Workflows/`.
4. **`src/Villsource.BuzMag.slnx`**:
   - Remove `<Folder Name="/VillsourceModules/Workflows/">...</Folder>`.
5. **Delete Legacy Module Directory**:
   - Delete `src/VillsourceModules/Workflows/` completely.
6. **Verify Zero Remaining References**:
   - Search `src/` for `Villsource.BuzMag.Workflows` and confirm **0 matches** remain.

---

## 4. Final Solution Verification Commands (Must Pass with 0 Warnings, 0 Errors)

```powershell
dotnet run --file src/MigrationHelper.cs -- --list
dotnet build src/Villsource.BuzMag.slnx
```
Confirm:
- `MigrationHelper.cs -- --list` lists `ApprovalDbContext` (`Approval`) cleanly and no longer lists `WorkflowsDbContext`.
- `dotnet build src/Villsource.BuzMag.slnx` succeeds with **`0 Warning(s)` and `0 Error(s)`**.

---

## 5. Mandatory Handoff Output File (`docs/plans/approval/handoffs/phase-6-output.md`)

Before ending your session, create `docs/plans/approval/handoffs/phase-6-output.md` containing:
1. **Final Solution Build & MigrationHelper Status** (`0 Warning(s), 0 Error(s)`).
2. **Cutover Summary**: Exact changes made to `Notifications`, `Leave`, `Host/Api`, `Host/DbMigrator`, `Migrations.PostgreSQL`, and confirmation that `src/VillsourceModules/Workflows` is completely removed.
3. **End-to-End Quick Reference**: Summary of how any future business module (`Purchase`, `Expense`, `TimeAttendance`, `People`) integrates with `Villsource.BuzMag.Approval.Contracts` (`IApprovalService.SubmitAsync` + `IIntegrationEventHandler<ApprovalCompletedIntegrationEvent>`).

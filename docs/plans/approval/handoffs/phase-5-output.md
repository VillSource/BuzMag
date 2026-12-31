# Phase 5 Handoff Output — Vertical Slice CQRS Features, Validators & HTTP Endpoints (`api/v1/approvals`)

## 1. Build Status

- `dotnet build src/VillsourceModules/Approval/Villsource.BuzMag.Approval/Villsource.BuzMag.Approval.csproj` (Debug): **Exit code 0 — 0 Warning(s), 0 Error(s)** (`Time Elapsed 00:00:17.46`).
- `dotnet build src/Villsource.BuzMag.slnx` (Debug, full solution): **Exit code 0 — 0 Warning(s), 0 Error(s)** (`Time Elapsed 00:01:05.28`).
- No test projects were created or modified per Phase 5 policy.

---

## 2. Created / Modified Files List

### Created
- `src/VillsourceModules/Approval/Villsource.BuzMag.Approval/Features/v1/Queries/ApprovalQueryAuthorizationHelper.cs`
- `src/VillsourceModules/Approval/Villsource.BuzMag.Approval/Features/v1/Queries/ApprovalPagedResponseHelper.cs`
- `src/VillsourceModules/Approval/Villsource.BuzMag.Approval/Features/v1/Queries/ListMySubmittedApprovals/ListMySubmittedApprovalsQueryValidator.cs`
- `src/VillsourceModules/Approval/Villsource.BuzMag.Approval/Features/v1/Queries/ListMySubmittedApprovals/ListMySubmittedApprovalsQueryHandler.cs`
- `src/VillsourceModules/Approval/Villsource.BuzMag.Approval/Features/v1/Queries/ListApprovalsSubmittedForMe/ListApprovalsSubmittedForMeQueryValidator.cs`
- `src/VillsourceModules/Approval/Villsource.BuzMag.Approval/Features/v1/Queries/ListApprovalsSubmittedForMe/ListApprovalsSubmittedForMeQueryHandler.cs`
- `src/VillsourceModules/Approval/Villsource.BuzMag.Approval/Features/v1/Queries/ListApprovalInbox/ListApprovalInboxQueryValidator.cs`
- `src/VillsourceModules/Approval/Villsource.BuzMag.Approval/Features/v1/Queries/ListApprovalInbox/ListApprovalInboxQueryHandler.cs`
- `src/VillsourceModules/Approval/Villsource.BuzMag.Approval/Features/v1/Queries/GetApprovalInboxCount/GetApprovalInboxCountQueryHandler.cs`
- `src/VillsourceModules/Approval/Villsource.BuzMag.Approval/Features/v1/Queries/GetApprovalDocumentDetail/GetApprovalDocumentDetailQueryValidator.cs`
- `src/VillsourceModules/Approval/Villsource.BuzMag.Approval/Features/v1/Queries/GetApprovalDocumentDetail/GetApprovalDocumentDetailQueryHandler.cs`
- `src/VillsourceModules/Approval/Villsource.BuzMag.Approval/Features/v1/Queries/GetApprovalBySource/GetApprovalBySourceQueryValidator.cs`
- `src/VillsourceModules/Approval/Villsource.BuzMag.Approval/Features/v1/Queries/GetApprovalBySource/GetApprovalBySourceQueryHandler.cs`
- `src/VillsourceModules/Approval/Villsource.BuzMag.Approval/Features/v1/Queries/GetApprovalLogs/GetApprovalLogsQueryValidator.cs`
- `src/VillsourceModules/Approval/Villsource.BuzMag.Approval/Features/v1/Queries/GetApprovalLogs/GetApprovalLogsQueryHandler.cs`
- `src/VillsourceModules/Approval/Villsource.BuzMag.Approval/Features/v1/Queries/GetAvailableApprovalActions/GetAvailableApprovalActionsQueryValidator.cs`
- `src/VillsourceModules/Approval/Villsource.BuzMag.Approval/Features/v1/Queries/GetAvailableApprovalActions/GetAvailableApprovalActionsQueryHandler.cs`
- `src/VillsourceModules/Approval/Villsource.BuzMag.Approval/Features/v1/Commands/SubmitApprovalAction/SubmitApprovalActionCommandValidator.cs`
- `src/VillsourceModules/Approval/Villsource.BuzMag.Approval/Features/v1/Commands/SubmitApprovalAction/SubmitApprovalActionCommandHandler.cs`
- `src/VillsourceModules/Approval/Villsource.BuzMag.Approval/Features/v1/Commands/AddApprovalComment/AddApprovalCommentCommandValidator.cs`
- `src/VillsourceModules/Approval/Villsource.BuzMag.Approval/Features/v1/Commands/AddApprovalComment/AddApprovalCommentCommandHandler.cs`
- `src/VillsourceModules/Approval/Villsource.BuzMag.Approval/Features/v1/Commands/WithdrawApprovalDocument/WithdrawApprovalDocumentCommandValidator.cs`
- `src/VillsourceModules/Approval/Villsource.BuzMag.Approval/Features/v1/Commands/WithdrawApprovalDocument/WithdrawApprovalDocumentCommandHandler.cs`
- `src/VillsourceModules/Approval/Villsource.BuzMag.Approval/Features/v1/Endpoints/ApprovalEndpoints.cs`

### Modified
- `src/VillsourceModules/Approval/Villsource.BuzMag.Approval/ApprovalModule.cs` (wired `group.MapApprovalEndpoints()` under `api/v{version:apiVersion}/approvals`)

---

## 3. Complete OpenAPI Route & Permission Table

All endpoints are mapped under `api/v{version:apiVersion}/approvals` (API version `1`, tag `Approvals`), require authentication (`RequireAuthorization()`), and declare `401 Unauthorized` and `403 Forbidden` problem responses. Literal route segments are registered before parameterized `/documents/{documentRefId}` routes.

| # | Method | Route Template | Operation Name | Request / Parameters | Response DTO (`200 OK`) | Required Permission Constant | Additional Metadata / Responses |
|---|---|---|---|---|---|---|---|
| 1 | `GET` | `/documents/my-submissions` | `ListMySubmittedApprovals` | `[AsParameters] ListMySubmittedApprovalsQuery` (`Scope`, `Source`, `DocumentType`, `Status`, `Keyword`, `PageNumber`, `PageSize`, `Sort`) | `PagedResponse<ApprovalDocumentSummaryDto>` | `ApprovalPermissions.Documents.View` | `Include(new PagedQueryValidator<...>())` |
| 2 | `GET` | `/documents/submitted-for-me` | `ListApprovalsSubmittedForMe` | `[AsParameters] ListApprovalsSubmittedForMeQuery` (`Source`, `DocumentType`, `Status`, `Keyword`, `PageNumber`, `PageSize`, `Sort`) | `PagedResponse<ApprovalDocumentSummaryDto>` | `ApprovalPermissions.Documents.View` | `Include(new PagedQueryValidator<...>())` |
| 3 | `GET` | `/documents/by-source/{source}/{documentType}/{documentNo}` | `GetApprovalBySource` | Route: `source`, `documentType`, `documentNo` | `ApprovalDocumentDetailDto` | `ApprovalPermissions.Documents.View` | Row-level visibility check · `404` |
| 4 | `GET` | `/inbox/count` | `GetApprovalInboxCount` | *(none)* | `ApprovalInboxCountDto` | `ApprovalPermissions.Inbox.View` | Single grouped count query |
| 5 | `GET` | `/inbox` | `ListApprovalInbox` | `[AsParameters] ListApprovalInboxQuery` (`Source`, `DocumentType`, `Keyword`, `OverdueOnly`, `PageNumber`, `PageSize`, `Sort`) | `PagedResponse<ApprovalInboxItemDto>` | `ApprovalPermissions.Inbox.View` | `Include(new PagedQueryValidator<...>())` |
| 6 | `GET` | `/documents/{documentRefId}/logs` | `GetApprovalLogs` | Route: `documentRefId` | `IReadOnlyList<ApprovalLogItemDto>` | `ApprovalPermissions.Documents.View` | Row-level visibility check · `404` |
| 7 | `GET` | `/documents/{documentRefId}/actions` | `GetAvailableApprovalActions` | Route: `documentRefId` | `AvailableApprovalActionsDto` | `ApprovalPermissions.Actions.View` | Delegates to `IApprovalDecisionService` · `404` |
| 8 | `POST` | `/documents/{documentRefId}/actions` | `SubmitApprovalAction` | Route: `documentRefId` · Body: `SubmitApprovalActionRequest` (`Action`, `Comment`, `ActionInput`, `ReviewRefId`) | `SubmitApprovalActionResponse` | `ApprovalPermissions.Actions.Execute` | `.WithIdempotency()` · `400`, `404`, `409`, `422` |
| 9 | `POST` | `/documents/{documentRefId}/comments` | `AddApprovalComment` | Route: `documentRefId` · Body: `AddApprovalCommentRequest` (`Comment`) | `ApprovalLogItemDto` | `ApprovalPermissions.Comments.Create` | `400`, `404` |
| 10 | `POST` | `/documents/{documentRefId}/withdraw` | `WithdrawApprovalDocument` | Route: `documentRefId` · Body: `WithdrawApprovalDocumentRequest?` (`Reason`) | `bool` | `ApprovalPermissions.Documents.Withdraw` | `404`, `409` |
| 11 | `GET` | `/documents/{documentRefId}` | `GetApprovalDocumentDetail` | Route: `documentRefId` | `ApprovalDocumentDetailDto` | `ApprovalPermissions.Documents.View` | Registered last among `/documents/*` GETs · Row-level visibility check · `404` |

### Key Implementation Notes
- **`PagedQueryValidator<T>` Usage**: `FSH.Framework.Web.Validation.PagedQueryValidator<T>` is `sealed`, so all three paged query validators inherit `AbstractValidator<T>` and call `Include(new PagedQueryValidator<T>())`, matching `Modules.Auditing`, `Modules.Identity`, and `Modules.Multitenancy`.
- **Handler / Validator Pairing**: Every `ICommandHandler` (3/3) and paginated `IQueryHandler` (3/3) plus the 4 parameterized non-paged read queries has a matching `public sealed {Name}Validator` registered via `AddValidatorsFromAssembly` in `ApprovalModule`. All Mediator handlers are `public sealed`, return `ValueTask<T>`, and use `.ConfigureAwait(false)` on every `await`.
- **Row-Level Document Visibility**: `ApprovalQueryAuthorizationHelper.EnsureCanViewAsync` permits viewing `GetApprovalDocumentDetail`, `GetApprovalBySource`, and `GetApprovalLogs` when the caller is:
  1. In role `RoleConstants.Admin`, OR
  2. `InitiatorUserId`, `AnchorUserId`, or `AnchorPersonRefId` (resolved via `IPeopleDirectoryService.GetPersonByUserIdAsync`), OR
  3. A current or past reviewer (`ReviewerUserId` or `ActionedByUserId`), OR
  4. An active delegate for a pending reviewer on an active (`Submitted`/`InReview`) document (checked via `IApprovalDecisionService.GetAvailableActionsForCurrentUserAsync(...).CanAct`).
- **Pending Reviewer Batching & `JsonDocument` Cloning**: List queries batch-fetch pending `ReviewerName` values in a single `ApprovalReviews` query per page (avoiding N+1/Cartesian joins). `ListApprovalInboxQueryHandler` clones `Payload.RootElement` in memory and disposes the query-projected `JsonDocument`.
- **Case-Insensitive Filtering**: Keyword searches use PostgreSQL `EF.Functions.ILike` with escaped `\`, `%`, and `_` wildcards.
- **Idempotency**: `POST /documents/{documentRefId}/actions` applies `.WithIdempotency()` (`IdempotencyEndpointFilter`), which is enabled by default via `EnableIdempotency = true` in `BuildingBlocks/Web/Extensions.cs`.

---

## 4. Notes for Phase 6 Executor

All Approval module contracts, services, event publishers, and HTTP endpoints required for `Leave` and `Notifications` cutover are built and ready:

1. **Submission & Cancellation (`IApprovalService`, `Villsource.BuzMag.Approval.Contracts.Services`)**:
   - `Task<SubmitApprovalResult> SubmitAsync(SubmitApprovalRequest request, CancellationToken cancellationToken = default)`
   - `Task<bool> CancelBySourceAsync(string source, string documentType, string documentNo, string? actorUserId = null, string? reason = null, CancellationToken cancellationToken = default)`
   - `Task<ApprovalDocumentDetailDto?> GetBySourceAsync(string source, string documentType, string documentNo, CancellationToken cancellationToken = default)`
2. **Integration Events (`Villsource.BuzMag.Approval.Contracts.Events`, published via FSH global `IOutboxStore`)**:
   - `ApprovalReviewerAssignedIntegrationEvent` — ready for `Notifications` consumer (notifies assigned `ReviewerUserId` with `Title`, `Message`, `SourceUrl`).
   - `ApprovalNoticeRequestedIntegrationEvent` — ready for `Notifications` consumer (notifies `RecipientUserId` with `Title`, `Message`, `SourceUrl`).
   - `ApprovalStatusChangedIntegrationEvent` — ready for `Leave` (and other source modules) consumer (`DocumentSource`, `DocumentType`, `DocumentNo`, `SourceDocumentRefId`, `BusinessStatus`, `StageName`, `AttemptNo`, `WorkflowInstanceId`, actor/comment fields).
   - `ApprovalCompletedIntegrationEvent` — ready for `Leave` (and other source modules) consumer (`DocumentSource`, `DocumentType`, `DocumentNo`, `SourceDocumentRefId`, `FinalOutcome`, `FinalStatus`, `ResultPayloadJson`, `AttemptNo`, `WorkflowInstanceId`, actor/comment fields).
3. **Host Registration**: `ApprovalModule` is registered in all 4 places (`Api/Program.cs` and `DbMigrator/Program.cs`) and `ApprovalEndpoints` are mapped automatically on `api/v{version:apiVersion}/approvals`.

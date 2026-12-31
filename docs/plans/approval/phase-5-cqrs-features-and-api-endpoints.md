# Phase 5 of 6 — Vertical Slice CQRS Features, Validators & HTTP Endpoints (`api/v1/approvals`)

> **Execution Session Guide**
> - **Recommended Model & Effort**: **Gemini Helium (`High` effort)** *(Alternative: `Gemini Helium (Medium)`)*
> - **Why**: Phase 5 is structured, repetitive Vertical Slice CQRS work (11 endpoints, Mediator `public sealed` handlers, `FluentValidation` validators, and EF Core `.AsNoTracking()` projections delegating mutations to `IApprovalDecisionService` built in Phase 3). **Helium (`High`)** executes this rapidly with minimal token usage.
> - **Prior Phase Handoff Inputs**: **Read `docs/plans/approval/handoffs/phase-1-output.md`, `docs/plans/approval/handoffs/phase-2-output.md`, AND `docs/plans/approval/handoffs/phase-3-output.md` FIRST** to verify exact `v1` Query/Command records, DTOs, `ApprovalDbContext` sets, and `IApprovalDecisionService` methods.
> - **Required Handoff Output**: Must write `docs/plans/approval/handoffs/phase-5-output.md` before finishing.
> - **Testing Policy**: **Do NOT create any test projects or write unit/integration tests.** Verify strictly via `dotnet build src/Villsource.BuzMag.slnx`.

---

## 1. System & Architecture Overview (Read First)

You are implementing **Phase 5 of 6** of the **Approval Module** (`src/VillsourceModules/Approval`) in the **Villsource BuzMag** modular monolith (.NET 10, EF Core 10, PostgreSQL, Finbuckle Multitenancy, Mediator 3.x, Elsa 3.11.3, FullStackHero architecture).

### 1.1 Endpoint Design Goals
The Approval HTTP API (`/api/v1/approvals`) serves all frontend screens independently of Elsa's runtime store (so historical documents, outcomes, and logs remain viewable even after Elsa auto-deletes instances after 7/30 days):
1. **Perspective 1 — Your Own Submissions** (`GET /documents/my-submissions`): Documents where `InitiatorUserId == currentUserId`, filterable by `Scope` (`Self` = you submitted for yourself; `OnBehalfOfOthers` = you submitted for someone else, e.g., manager submitting leave for team member; `All` = both).
2. **Perspective 2 — Submitted For You by Someone Else** (`GET /documents/submitted-for-me`): Documents where `(AnchorUserId == currentUserId || AnchorPersonRefId == currentPersonRefId) && IsOnBehalf == true` (e.g., leave request your manager submitted for you).
3. **Perspective 3 — Waiting Your Action (Inbox)** (`GET /inbox` & `GET /inbox/count`): Documents where you hold a `Pending` `ApprovalReview` (supports both single-step sequential PO/PR reviews and concurrent no-queue parallel Project Document reviews).
4. **Document Detail, Source Traceback & Immutable Audit Logs** (`GET /documents/{documentRefId}`, `GET /documents/by-source/{source}/{documentType}/{documentNo}`, `GET /documents/{documentRefId}/logs`).
5. **Dynamic UI Screen Action Builder & Review Execution**:
   - `GET /documents/{documentRefId}/actions` — Checks caller's `ApprovalReview` permission and returns allowed actions (standard + custom) with full **JSON UI Metadata** (`label`, `variant`, `color`, `icon`, `requiresComment`, `confirm`, dynamic `fields`).
   - `POST /documents/{documentRefId}/actions` — Submits review/action + optional user JSON form input (`ActionInput`) with idempotency protection.
   - `POST /documents/{documentRefId}/comments` — Lets parallel reviewers post review comments without closing their review early.
   - `POST /documents/{documentRefId}/withdraw` — Allows `Anchor` or `Initiator` to withdraw an active document when permitted.

### 1.2 Non-Negotiable FSH Golden Rules
1. **Mediator Handlers**: Must be `public sealed`, return `ValueTask<T>`, and call `.ConfigureAwait(false)` on every `await`.
2. **Validator Pairing (Enforced by `HandlerValidatorPairingTests`)**:
   - **Every** `ICommandHandler` MUST have a matching `public sealed {CommandName}Validator : AbstractValidator<{CommandName}>`.
   - **Every** paginated `IQueryHandler` (`IPagedQuery`) MUST have a matching `public sealed {QueryName}Validator : PagedQueryValidator<{QueryName}>` (inspect `src/BuildingBlocks/Web/Validation/PagedQueryValidator.cs` first!).
3. **Route Ordering**: Register literal segments (`/documents/my-submissions`, `/documents/submitted-for-me`, `/documents/by-source/...`, `/inbox/count`) **before** parameterized `/documents/{documentRefId}` routes!
4. **TreatWarningsAsErrors is ON** and **do NOT modify `src/BuildingBlocks`**.

---

## 2. Phase 5 Scope & Guardrails

### In Scope
1. Read `phase-1-output.md`, `phase-2-output.md`, and `phase-3-output.md`.
2. Inspect `src/BuildingBlocks/Web/Validation/PagedQueryValidator.cs`, `src/BuildingBlocks/Web/Idempotency/Extensions.cs`, and an existing endpoint file (e.g., `src/VillsourceModules/Leave/Villsource.BuzMag.Leave/Features/v1/Requests/LeaveRequestEndpoints.cs`) to match exact pagination, `RequirePermission`, and OpenAPI metadata conventions.
3. Implement all Query Handlers, Command Handlers, and FluentValidation Validators under `src/VillsourceModules/Approval/Villsource.BuzMag.Approval/Features/v1/`.
4. Implement Minimal API endpoint mappings and wire them into `ApprovalModule.MapEndpoints`.

### Out of Scope (Do NOT Touch in Phase 5)
- Do **not** modify `Leave`, `Notifications`, or legacy `Workflows` yet (that is Phase 6).
- Do **not** write test projects.

---

## 3. Detailed Step-by-Step Implementation Instructions

### Step 5.1 — Implement List & Count Query Slices (`Features/v1/Queries/`)

Inject `ApprovalDbContext`, `ICurrentUser`, and `IPeopleDirectoryService` (only needed if `AnchorUserId` might be null and caller's `PersonRefId` fallback is helpful). Always throw `UnauthorizedException` if `!currentUser.IsAuthenticated()` or `currentUser.GetUserId() == Guid.Empty`.

1. **`ListMySubmittedApprovals/`**:
   - `ListMySubmittedApprovalsQueryValidator : PagedQueryValidator<ListMySubmittedApprovalsQuery>` (validate `PageSize` <= 100, max lengths on `Source`, `DocumentType`, `Keyword`).
   - `ListMySubmittedApprovalsQueryHandler`:
     - Base query: `dbContext.ApprovalDocuments.AsNoTracking().Where(d => d.InitiatorUserId == userId)`.
     - Scope filter:
       - `ApprovalSubmissionScope.Self` → `Where(d => !d.IsOnBehalf)`
       - `ApprovalSubmissionScope.OnBehalfOfOthers` → `Where(d => d.IsOnBehalf)`
       - `ApprovalSubmissionScope.All` → no `IsOnBehalf` filter.
     - Apply optional `Source`, `DocumentType`, `Status`, and case-insensitive `Keyword` (`DocumentNo`, `Title`, `AnchorName`) filters.
     - Order by `SubmittedAtUtc` descending, project `PendingReviewerNames` from `d.Reviews.Where(r => r.Status == ApprovalReviewStatus.Pending).Select(r => r.ReviewerName)`, and return `PagedResponse<ApprovalDocumentSummaryDto>`.

2. **`ListApprovalsSubmittedForMe/`**:
   - `ListApprovalsSubmittedForMeQueryValidator : PagedQueryValidator<ListApprovalsSubmittedForMeQuery>`
   - `ListApprovalsSubmittedForMeQueryHandler`:
     - Resolve caller's `userId` and optional `personRefId` (via `peopleDirectoryService.GetPersonByUserIdAsync(userId, cancellationToken: ct)`).
     - Filter: `d.IsOnBehalf && (d.AnchorUserId == userId || (personRefId != null && d.AnchorPersonRefId == personRefId))`.
     - Apply `Source`, `DocumentType`, `Status`, `Keyword`, order by `SubmittedAtUtc` descending, return `PagedResponse<ApprovalDocumentSummaryDto>`.

3. **`ListApprovalInbox/` & `GetApprovalInboxCount/`**:
   - `ListApprovalInboxQueryValidator : PagedQueryValidator<ListApprovalInboxQuery>`
   - `ListApprovalInboxQueryHandler`:
     - Query `dbContext.ApprovalReviews.AsNoTracking()` joined to `ApprovalDocuments` and `ApprovalStages` where:
       `review.ReviewerUserId == userId && review.Status == ApprovalReviewStatus.Pending && !doc.IsDeleted && (doc.Status == ApprovalDocumentStatus.Submitted || doc.Status == ApprovalDocumentStatus.InReview)`.
     - Apply `Source`, `DocumentType`, `Keyword`, and `OverdueOnly` (`review.DueAtUtc != null && review.DueAtUtc < nowUtc`).
     - Order by `review.DueAtUtc == null`, `review.DueAtUtc` ascending, then `review.AssignedAtUtc` descending.
     - Project `Payload = doc.Payload.RootElement.Clone()` into `ApprovalInboxItemDto` and return `PagedResponse<ApprovalInboxItemDto>`.
   - `GetApprovalInboxCountQueryHandler`:
     - Single grouped or two fast indexed count queries on `ApprovalReviews` for `ReviewerUserId == userId && Status == Pending` returning `ApprovalInboxCountDto(totalPending, overdueCount)`.

---

### Step 5.2 — Implement Detail, Source Traceback, Logs & Available Actions Queries

Every read query (`GetApprovalDocumentDetail`, `GetApprovalBySource`, `GetApprovalLogs`) must verify **document visibility authorization**:
- Caller may view the document if **any** of the following holds:
  1. `doc.InitiatorUserId == userId` or `doc.AnchorUserId == userId` (or `AnchorPersonRefId == callerPersonRefId`), OR
  2. `doc.Reviews.Any(r => r.ReviewerUserId == userId)` (current or past reviewer on this document), OR
  3. Caller is a current active delegate for a pending reviewer (via `IApprovalDecisionService` helper).
  *(Note: endpoint already enforces `RequirePermission(ApprovalPermissions.Documents.View)`; this row-level check prevents an ordinary employee from reading another employee's private leave/salary approval payload by guessing a `ReferenceId` unless they are an admin role like `RoleConstants.Admin`! Check `currentUser.IsInRole(RoleConstants.Admin)` to allow tenant admins full visibility).*

1. **`GetApprovalDocumentDetail/`**:
   - `GetApprovalDocumentDetailQueryValidator` (`RuleFor(x => x.DocumentRefId).NotEmpty().MaximumLength(64)`).
   - `GetApprovalDocumentDetailQueryHandler`: Loads document with ordered `Stages` -> `Reviews`, plus sibling `Attempts` sharing `(Source, DocumentType, DocumentNo)`. Throws `NotFoundException` if missing.
2. **`GetApprovalBySource/`**:
   - `GetApprovalBySourceQueryValidator` (`Source`, `DocumentType`, `DocumentNo` not empty).
   - `GetApprovalBySourceQueryHandler`: Delegates to `IApprovalService.GetBySourceAsync(...)` (plus visibility check); throws `NotFoundException` if null.
3. **`GetApprovalLogs/`**:
   - `GetApprovalLogsQueryValidator` (`DocumentRefId` not empty).
   - `GetApprovalLogsQueryHandler`: Verifies document visibility, then loads `ApprovalLogs.AsNoTracking().Where(l => l.ApprovalDocumentId == doc.Id).OrderBy(l => l.SequenceNo)` and maps to `IReadOnlyList<ApprovalLogItemDto>`.
4. **`GetAvailableApprovalActions/`**:
   - `GetAvailableApprovalActionsQueryValidator` (`DocumentRefId` not empty).
   - `GetAvailableApprovalActionsQueryHandler`: Delegates directly to `IApprovalDecisionService.GetAvailableActionsForCurrentUserAsync(query.DocumentRefId, cancellationToken)`.

---

### Step 5.3 — Implement Command Slices (`Features/v1/Commands/`)

1. **`SubmitApprovalAction/`**:
   - `SubmitApprovalActionCommandValidator : AbstractValidator<SubmitApprovalActionCommand>`:
     - `DocumentRefId` NotEmpty, MaxLength(64)
     - `Action` NotEmpty, MaxLength(128)
     - `Comment` MaxLength(4000)
     - `ReviewRefId` MaxLength(64)
   - `SubmitApprovalActionCommandHandler`: Delegates to `approvalDecisionService.SubmitActionAsync(command, cancellationToken)`.

2. **`AddApprovalComment/`**:
   - `AddApprovalCommentCommandValidator : AbstractValidator<AddApprovalCommentCommand>`:
     - `DocumentRefId` NotEmpty, MaxLength(64)
     - `Comment` NotEmpty, MaxLength(4000)
   - `AddApprovalCommentCommandHandler`: Delegates to `approvalDecisionService.AddCommentAsync(command.DocumentRefId, command.Comment, cancellationToken)`.

3. **`WithdrawApprovalDocument/`**:
   - `WithdrawApprovalDocumentCommandValidator : AbstractValidator<WithdrawApprovalDocumentCommand>`:
     - `DocumentRefId` NotEmpty, MaxLength(64)
     - `Reason` MaxLength(4000)
   - `WithdrawApprovalDocumentCommandHandler`: Delegates to `approvalDecisionService.WithdrawAsync(command.DocumentRefId, command.Reason, cancellationToken)`.

---

### Step 5.4 — Map Minimal API Endpoints (`Features/v1/Endpoints/ApprovalEndpoints.cs`)

Wire under `api/v{version:apiVersion}/approvals` in `ApprovalModule.MapEndpoints` (all routes `.RequireAuthorization()`, with `.WithName(...)`, `.WithSummary(...)`, `.Produces<...>(200)`, `.ProducesProblem(...)`):

1. `GET /documents/my-submissions` → `RequirePermission(ApprovalPermissions.Documents.View)` (`WithName("ListMySubmittedApprovals")`)
2. `GET /documents/submitted-for-me` → `RequirePermission(ApprovalPermissions.Documents.View)` (`WithName("ListApprovalsSubmittedForMe")`)
3. `GET /documents/by-source/{source}/{documentType}/{documentNo}` → `RequirePermission(ApprovalPermissions.Documents.View)` (`WithName("GetApprovalBySource")`)
4. `GET /inbox/count` → `RequirePermission(ApprovalPermissions.Inbox.View)` (`WithName("GetApprovalInboxCount")`)
5. `GET /inbox` → `RequirePermission(ApprovalPermissions.Inbox.View)` (`WithName("ListApprovalInbox")`)
6. `GET /documents/{documentRefId}/logs` → `RequirePermission(ApprovalPermissions.Documents.View)` (`WithName("GetApprovalLogs")`)
7. `GET /documents/{documentRefId}/actions` → `RequirePermission(ApprovalPermissions.Actions.View)` (`WithName("GetAvailableApprovalActions")`)
8. `POST /documents/{documentRefId}/actions` → `RequirePermission(ApprovalPermissions.Actions.Execute)` + idempotency filter if enabled in `BuildingBlocks/Web/Idempotency` (`WithName("SubmitApprovalAction")`)
9. `POST /documents/{documentRefId}/comments` → `RequirePermission(ApprovalPermissions.Comments.Create)` (`WithName("AddApprovalComment")`)
10. `POST /documents/{documentRefId}/withdraw` → `RequirePermission(ApprovalPermissions.Documents.Withdraw)` (`WithName("WithdrawApprovalDocument")`)
11. `GET /documents/{documentRefId}` *(registered last among `/documents/...` GETs!)* → `RequirePermission(ApprovalPermissions.Documents.View)` (`WithName("GetApprovalDocumentDetail")`)

---

## 4. Verification Commands (Must Pass with 0 Warnings, 0 Errors)

```powershell
dotnet build src/VillsourceModules/Approval/Villsource.BuzMag.Approval/Villsource.BuzMag.Approval.csproj
dotnet build src/Villsource.BuzMag.slnx
```

---

## 5. Mandatory Handoff Output File (`docs/plans/approval/handoffs/phase-5-output.md`)

Before ending your session, create `docs/plans/approval/handoffs/phase-5-output.md` containing:
1. **Build Status**: Confirmation of `0 Warning(s), 0 Error(s)` on `src/Villsource.BuzMag.slnx`.
2. **Created / Modified Files List**.
3. **Complete OpenAPI Route & Permission Table**: Exact HTTP method, route template, operation name, request/response DTO types, and required permission constant for all 11 endpoints.
4. **Notes for Phase 6 Executor**: Confirmation that `IApprovalService`, `ApprovalReviewerAssignedIntegrationEvent`, `ApprovalNoticeRequestedIntegrationEvent`, `ApprovalStatusChangedIntegrationEvent`, and `ApprovalCompletedIntegrationEvent` are ready for `Leave` and `Notifications` cutover.

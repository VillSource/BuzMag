# Phase 2 Handoff Output — Query Handlers & Query Authorization

> **Status**: Complete  
> **Target Errors Fixed**: 11 / 11 (`S138`, `S1541`, `S3776`)  
> **Remaining Errors in `src/VillsourceModules/Approval`**: **43** (`Approval.Contracts`: **0**, `Approval.Workflows`: **0**, `Approval`: **43**)

---

## 1. Files Modified / Added

### Added Files
1. `src/VillsourceModules/Approval/Villsource.BuzMag.Approval/Features/v1/Queries/ApprovalDocumentSummaryQueryHelper.cs`
   - Shared `internal static class ApprovalDocumentSummaryQueryHelper` consolidating duplicated filtering, projection, paging, pending-reviewer loading, and DTO mapping logic from `ListMySubmittedApprovalsQueryHandler` and `ListApprovalsSubmittedForMeQueryHandler`:
     - `public static IQueryable<ApprovalDocument> ApplyCommonDocumentFilters(IQueryable<ApprovalDocument> query, string? source, string? documentType, ApprovalDocumentStatus? status)`
     - `public static IQueryable<DocumentSummaryRow> ProjectToSummaryRows(IQueryable<ApprovalDocument> query)`
     - `public static Task<PagedResponse<ApprovalDocumentSummaryDto>> BuildPagedSummaryResponseAsync(ApprovalDbContext dbContext, IQueryable<ApprovalDocument> filteredQuery, int? pageNumber, int? pageSize, CancellationToken cancellationToken)`
     - `public static Task<Dictionary<Guid, List<string>>> LoadPendingReviewerNamesAsync(ApprovalDbContext dbContext, IReadOnlyCollection<Guid> documentIds, CancellationToken cancellationToken)`
     - `private static ApprovalDocumentSummaryDto MapToDto(DocumentSummaryRow row, Dictionary<Guid, List<string>> pendingReviewersByDoc)`
     - `internal sealed record DocumentSummaryRow(...)`

### Modified Files
1. `src/VillsourceModules/Approval/Villsource.BuzMag.Approval/Features/v1/Queries/ApprovalQueryAuthorizationHelper.cs`
   - Deduplicated both `EnsureCanViewAsync` overloads (`ApprovalDocument` and `ApprovalDocumentDetailDto`) into shared private helpers with a `private readonly record struct ViewAuthContext(...)` (using `IsReviewerParticipant` to avoid `S3218` shadowing of the `IsParticipantReviewer` methods):
     - `private static Task EnsureCanViewCoreAsync(ViewAuthContext context, string userId, ICurrentUser currentUser, IPeopleDirectoryService peopleDirectoryService, IApprovalDecisionService approvalDecisionService, CancellationToken cancellationToken)`
     - `private static bool IsParticipantReviewer(ApprovalDocument document, string userId)`
     - `private static bool IsParticipantReviewer(ApprovalDocumentDetailDto detail, string userId)`
     - `private static bool IsDirectActor(ViewAuthContext context, string userId)`
     - `private static bool EqualsIgnoreCase(string? left, string right)`
     - `private static Task<bool> IsAnchorPersonAsync(string anchorPersonRefId, string userId, IPeopleDirectoryService peopleDirectoryService, CancellationToken cancellationToken)`
     - `private static Task<bool> CanActOnActiveDocumentAsync(ViewAuthContext context, IApprovalDecisionService approvalDecisionService, CancellationToken cancellationToken)`
   - Preserved exact check order and short-circuiting (`Admin` → `Initiator/AnchorUser/Reviewer` → `AnchorPersonRefId` → active `CanAct` → `ForbiddenException`) and the subtle difference between `ApprovalDocument` (checks both `ReviewerUserId` and `ActionedByUserId`, active = `!document.IsTerminal`) and `ApprovalDocumentDetailDto` (checks `ReviewerUserId`, active = `Submitted or InReview`).
2. `src/VillsourceModules/Approval/Villsource.BuzMag.Approval/Features/v1/Queries/ListApprovalInbox/ListApprovalInboxQueryHandler.cs`
   - Introduced `private sealed record JoinedReview(ApprovalReview Review, ApprovalDocument Document, ApprovalStage Stage)` to replace anonymous join projection and keep every query helper strongly typed and EF Core SQL-translatable.
   - Extracted from `Handle`:
     - `private static IQueryable<JoinedReview> BuildBaseQuery(ApprovalDbContext dbContext, string userId)`
     - `private static IQueryable<JoinedReview> ApplyFilters(IQueryable<JoinedReview> joined, ListApprovalInboxQuery query, DateTimeOffset nowUtc)`
     - `private static IQueryable<JoinedReview> ApplyKeywordFilter(IQueryable<JoinedReview> joined, string? keyword)`
     - `private static IQueryable<InboxRow> ProjectRows(IQueryable<JoinedReview> joined)`
     - `private static ApprovalInboxItemDto MapToDto(InboxRow row, DateTimeOffset nowUtc)`
   - Preserved `ApprovalPagedResponseHelper.CreateAsync(...)` paging and `using JsonDocument payloadDoc = row.Payload;` disposal.
3. `src/VillsourceModules/Approval/Villsource.BuzMag.Approval/Features/v1/Queries/ListApprovalInboxHistory/ListApprovalInboxHistoryQueryHandler.cs`
   - Introduced `private sealed record JoinedReview(ApprovalReview Review, ApprovalDocument Document, ApprovalStage Stage)`.
   - Extracted from `Handle`:
     - `private static IQueryable<JoinedReview> BuildBaseQuery(ApprovalDbContext dbContext, string userId)`
     - `private static IQueryable<JoinedReview> ApplyDocumentFilters(IQueryable<JoinedReview> joined, ListApprovalInboxHistoryQuery query)`
     - `private static IQueryable<JoinedReview> ApplyStatusFilters(IQueryable<JoinedReview> joined, ListApprovalInboxHistoryQuery query)`
     - `private static IQueryable<JoinedReview> ApplyOverdueFilter(IQueryable<JoinedReview> joined, bool? overdueOnly, DateTimeOffset nowUtc)`
     - `private static IQueryable<JoinedReview> ApplyKeywordFilter(IQueryable<JoinedReview> joined, string? keyword)`
     - `private static IQueryable<InboxHistoryRow> ProjectRows(IQueryable<JoinedReview> joined)`
     - `private static ApprovalInboxHistoryItemDto MapToDto(InboxHistoryRow row, DateTimeOffset nowUtc)`
     - `private static bool IsHistoryItemOverdue(DateTimeOffset? dueAtUtc, DateTimeOffset? reviewedAtUtc, DateTimeOffset nowUtc)`
   - Preserved `.ToPagedResponseAsync(query, cancellationToken)` paging, exact overdue semantics, and `using JsonDocument payloadDoc = row.Payload;` disposal.
4. `src/VillsourceModules/Approval/Villsource.BuzMag.Approval/Features/v1/Queries/ListApprovalsSubmittedForMe/ListApprovalsSubmittedForMeQueryHandler.cs`
   - Delegates common filters, projection, paging, pending-reviewer loading, and DTO mapping to `ApprovalDocumentSummaryQueryHelper`.
   - Kept `private static IQueryable<ApprovalDocument> ApplyKeywordFilter(IQueryable<ApprovalDocument> query, string? keyword)` searching `DocumentNo`, `Title`, and **`InitiatorName`** (exact existing behavior).
   - Removed dependency on `ListMySubmittedApprovalsQueryHandler`.
5. `src/VillsourceModules/Approval/Villsource.BuzMag.Approval/Features/v1/Queries/ListMySubmittedApprovals/ListMySubmittedApprovalsQueryHandler.cs`
   - Delegates common filters, projection, paging, pending-reviewer loading, and DTO mapping to `ApprovalDocumentSummaryQueryHelper`.
   - Extracted `private static IQueryable<ApprovalDocument> ApplyScopeFilter(IQueryable<ApprovalDocument> query, ApprovalSubmissionScope scope)`.
   - Kept `private static IQueryable<ApprovalDocument> ApplyKeywordFilter(IQueryable<ApprovalDocument> query, string? keyword)` searching `DocumentNo`, `Title`, and **`AnchorName`** (exact existing behavior).
   - Moved `LoadPendingReviewerNamesAsync` and `DocumentSummaryRow` to `ApprovalDocumentSummaryQueryHelper` (verified no other references in `src/VillsourceModules/Approval` or `src/Tests`).

---

## 2. Verification Results

Command:
```powershell
$out = dotnet build src/VillsourceModules/Approval/Villsource.BuzMag.Approval/Villsource.BuzMag.Approval.csproj --no-restore 2>&1
$queryHits = $out | Select-String "Features\\v1\\Queries"
$nonSonar = $out | Select-String ": (error|warning) (?!S\d+:)" | Select-Object -Unique
$sonar = $out | Select-String ": error S\d+:" | Select-Object -Unique
```

Result:
- `Features\v1\Queries` hits: **0** (all 5 target files + new helper have **0 errors / 0 warnings**)
- Non-Sonar errors/warnings: **0**
- Unique Sonar errors in `Villsource.BuzMag.Approval`: **43** (down from 54 — exact Phase 2 target)

*(Note: Initial build caught one `S3218` member-shadowing error on `ViewAuthContext.IsParticipantReviewer` in `ApprovalQueryAuthorizationHelper.cs`; renamed the record struct field to `IsReviewerParticipant` and rebuilt cleanly.)*

---

## 3. Notes for Phase 3
- No rule suppressions, `.editorconfig`, or `SonarLint.xml` changes were made.
- No files in `Domain/`, `Services/`, `Contracts/`, `Workflows/`, or `src/BuildingBlocks` were touched.
- All query filters, sorting expressions, and projections remain 100% `IQueryable<T>` SQL-translatable (no client-side evaluation introduced).
- Exact keyword search differences (`AnchorName` vs `InitiatorName`) and pagination helper differences (`ApprovalPagedResponseHelper.CreateAsync` vs `.ToPagedResponseAsync`) were preserved.
- No `git commit` was created; changes are ready for coordinator verification and commit.

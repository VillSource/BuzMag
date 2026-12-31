# Phase 5 Handoff Output — Decision & Quorum Engine (`ApprovalDecisionService`) + Final Verification Gate

> **Status**: Complete (FINAL PHASE — ALL 5 PHASES DONE)  
> **Target Errors Fixed**: 12 / 12 (`S104`, `S138`, `S1541`, `S3776`)  
> **Total Refactor Progress**: **60 / 60** local Sonar maintainability errors resolved  
> **Remaining Errors in `src/VillsourceModules/Approval`**: **0** (`Approval.Contracts`: **0**, `Approval.Workflows`: **0**, `Approval`: **0**)

---

## 1. Files Modified / Added

### Modified Files
1. `src/VillsourceModules/Approval/Villsource.BuzMag.Approval/Services/ApprovalDecisionService.cs`
   - Retains the primary constructor and all 4 public `IApprovalDecisionService` entrypoints (`GetAvailableActionsForCurrentUserAsync`, `SubmitActionAsync`, `AddCommentAsync`, `WithdrawAsync`) with unchanged signatures and DI registration.
   - Decomposed core orchestration into focused private helpers:
     - `LoadDocumentOrThrowAsync(string normalizedRefId, bool asNoTracking, CancellationToken cancellationToken)`
     - `LoadActiveDocumentAndStageAsync(string normalizedRefId, CancellationToken cancellationToken)`
     - `EnsureNotTerminalConflict(ApprovalDocument document)`
     - `ValidateAndResolveAction(ApprovalStage activeStage, SubmitApprovalActionCommand command)`
     - `RecordDecisionAndPersistAsync(...)`
     - `SaveChangesOrThrowConflictAsync(string conflictMessage, CancellationToken cancellationToken)`
     - `ResumeBookmarkIfStageCompletedAsync(...)`
     - `BuildSubmitActionResponseAsync(...)`
     - `TryCancelWorkflowBestEffortAsync(string workflowInstanceId, string documentRefId, CancellationToken cancellationToken)`
     - `TryGetWinningOutcome(StageEvaluationResult evaluation, [NotNullWhen(true)] out string? winningOutcome)`
     - `ResolveStageBookmarkId(ApprovalStage activeStage, ApprovalReview matchedReview, string winningOutcome)`
     - `BuildAvailableActionsDto(...)`, `CanActOnStage(...)`, `CanCommentOnDocument(...)`, `ResolveAvailableActionDefinitions(...)`, `ResolveActorDisplayName(...)`

### Added Partial Files
1. `src/VillsourceModules/Approval/Villsource.BuzMag.Approval/Services/ApprovalDecisionService.Authorization.cs`
   - `public sealed partial class ApprovalDecisionService` containing caller authorization, dynamic post-open delegation matching, and participant/withdrawal predicates:
     - `FindActiveStageReviewIfOpenAsync(...)`
     - `ResolveAuthorizedReviewAsync(...)`
     - `EnsureCallerCanCommentAsync(...)`
     - `EnsureCallerCanWithdraw(ApprovalDocument document, string currentUserId)`
     - `FindCallerPendingReviewAsync(...)`
     - `FilterCandidatePendingReviews(ApprovalDocument document, ApprovalStage activeStage, string? requestedReviewRefId)`
     - `TryMatchDirectPendingReview(List<ApprovalReview> candidates, string currentUserId)`
     - `TryMatchDelegatedPendingReviewAsync(...)`
     - `LoadActiveDelegatorsOrEmptyAsync(string callerPositionRefId, string documentTypeCode, CancellationToken cancellationToken)`
     - `CollectDelegatorIdentifiers(IReadOnlyDictionary<string, IReadOnlyList<PositionIncumbentWorkerDto>> delegatorIncumbents)`
     - `FindDelegatedReviewMatch(List<ApprovalReview> candidates, HashSet<string> delegatorUserIds, HashSet<string> delegatorPersonRefIds)`
     - `GetActivePendingStage`, `IsSubmitterOrSubject`, `IsDocumentParticipant`, `CanCallerWithdraw`, `IsTerminalStatus`, `RequireCurrentUserId`
     - Private records: `AuthorizedReviewContext`, `CommentActorContext`
2. `src/VillsourceModules/Approval/Villsource.BuzMag.Approval/Services/ApprovalDecisionService.Evaluation.cs`
   - `public sealed partial class ApprovalDecisionService` containing stage completion/quorum evaluation, snapshot serialization, JSON input parsing, private records, and `[LoggerMessage]` declarations:
     - `EvaluateStageCompletion(ApprovalDocument document, ApprovalStage activeStage, string actionTaken, DateTimeOffset nowUtc)`
     - `TallyStageReviews(ApprovalDocument document, ApprovalStage activeStage)`
     - `EvaluateSingleOrFirstResponderStage(StageTally tally, string actionTaken, DateTimeOffset nowUtc)`
     - `EvaluateParallelAllStage(StageTally tally, HashSet<string> shortCircuitActions, string actionTaken, DateTimeOffset nowUtc)`
     - `EvaluateParallelQuorumStage(ApprovalStage activeStage, StageTally tally, HashSet<string> shortCircuitActions, string actionTaken, DateTimeOffset nowUtc)`
     - `ComputeRequiredApprovals(ApprovalStage activeStage, int totalCount)`
     - `EvaluateParallelCollectAllStage(StageTally tally, string actionTaken)`
     - `SelectCollectAllOutcome(StageTally tally, string actionTaken)`
     - `SupersedePending`, `IsPositiveDecision`, `SelectMostSevereNonApproveOutcome`, `SerializeStageReviewsSnapshot`, `ParseOptionalActionInput`
     - Private records: `StageTally`, `StageEvaluationResult`, `DocumentStatusSnapshot`
     - Preserved `[LoggerMessage]` methods: `LogBookmarkResumeFailed`, `LogMissingBookmarkOnStageCompletion`, `LogCancelWorkflowWarning`

---

## 2. Behavior Preservation Verification

- **HTTP status codes, exception types, and error messages unchanged**: `NotFoundException` (404), `ForbiddenException` (403), `CustomException` (409 Conflict for terminal document / no active stage / `DbUpdateConcurrencyException`; 400 BadRequest for disallowed action / terminal comment / invalid JSON action input).
- **Caller authorization & dynamic post-open delegation unchanged**: Exact precedence preserved (direct `ApprovalReview` match first, then `IChainOfCommandService.ResolveActiveDelegatorsAsync` + `IPeopleDirectoryService.GetIncumbentsByPositionRefIdsAsync` fallback matching by `ReviewerUserId` or `ReviewerPersonRefId`).
- **Stage evaluation & quorum math unchanged**: Exact tally filtering (`Pending | Reviewed | Superseded`), short-circuit handling, `ParallelAll`, `ParallelQuorum`, `ParallelPercent` (`Math.Ceiling` + `Math.Clamp`), mathematical-impossibility deadlock avoidance, `ParallelCollectAll` tie-breaking, and pending review superseding preserved verbatim.
- **Elsa bookmark resumption & status reload unchanged**: Exact bookmark resolution precedence (`ActionBookmarkId ?? matchedReview.BookmarkIdOverride ?? activeStage.BookmarkId`), `ApprovalResumeStimulus` payload, `AllReviewsJson` serialization, best-effort warning logging, and post-resume `AsNoTracking()` status snapshot reload preserved verbatim.
- **Guardrails honored**: Zero `#pragma warning disable` / `[SuppressMessage]` for `S104`, `S138`, `S1541`, or `S3776` across `src/VillsourceModules/Approval` (verified via recursive scan = 0 matches); `.editorconfig`, `SonarLint.xml`, `Directory.Build.props`, and `src/BuildingBlocks` untouched.

---

## 3. Final End-to-End Verification Gate Results

| Verification Check | Command | Result |
|---|---|---|
| `Approval.Contracts` build | `dotnet build src/VillsourceModules/Approval/Villsource.BuzMag.Approval.Contracts/Villsource.BuzMag.Approval.Contracts.csproj --no-restore` | **Build succeeded — 0 Warning(s), 0 Error(s)** |
| `Approval` build | `dotnet build src/VillsourceModules/Approval/Villsource.BuzMag.Approval/Villsource.BuzMag.Approval.csproj --no-restore` | **Build succeeded — 0 Warning(s), 0 Error(s)** |
| `Approval.Workflows` build | `dotnet build src/VillsourceModules/Approval/Villsource.BuzMag.Approval.Workflows/Villsource.BuzMag.Approval.Workflows.csproj --no-restore` | **Build succeeded — 0 Warning(s), 0 Error(s)** |
| Full solution build | `dotnet build src/Villsource.BuzMag.slnx --no-restore` | **Build succeeded — 0 Warning(s), 0 Error(s)** |
| Architecture tests | `dotnet test src/Tests/Architecture.Tests/Architecture.Tests.csproj --no-build` | **Passed! — 51 / 51 passed, 0 failed, 0 skipped** |
| Approval unit tests | Checked `src/VillsourceModules/Approval` and `src/Tests` | No separate Approval unit test project exists |
| Sonar rule suppressions | Recursive scan of `src/VillsourceModules/Approval/**/*.cs` for `S104\|S138\|S1541\|S3776` | **0 matches** |

---

## 4. Final 5-Phase Summary

| Phase | Scope | Errors Resolved | Remaining |
|---|---|---:|---:|
| Baseline | `src/VillsourceModules/Approval` | — | 60 |
| Phase 1 | 4 Workflow builders, `ApprovalDocumentConfiguration`, `ApprovalEndpoints` | 6 | 54 |
| Phase 2 | `ApprovalQueryAuthorizationHelper`, 4 paginated query handlers | 11 | 43 |
| Phase 3 | `ApprovalDocument`, `ApprovalPayloadHelper`, `ApprovalActionMetadataHelper` | 13 | 30 |
| Phase 4 | `ApprovalService`, `ApprovalRuntimeBridge`, `ApproverResolverService` | 18 | 12 |
| **Phase 5** | **`ApprovalDecisionService` + full solution & architecture gate** | **12** | **0** |
| **Total** | **All Approval module projects (`Contracts`, `Approval`, `Workflows`)** | **60 / 60** | **0** |

No `git commit` was created; all Phase 5 changes and handoff documentation are ready for coordinator review and commit.

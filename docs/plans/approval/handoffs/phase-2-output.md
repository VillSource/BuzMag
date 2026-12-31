# Phase 2 Handoff Output — Domain Model, `ApprovalDbContext`, Host Wiring & PostgreSQL Migration

## 1. Build & Migration Status

- `dotnet build src/VillsourceModules/Approval/Villsource.BuzMag.Approval/Villsource.BuzMag.Approval.csproj`: **Exit code 0 — 0 Warning(s), 0 Error(s)**.
- `dotnet build src/Host/Villsource.BuzMag.Api/Villsource.BuzMag.Api.csproj --no-restore`: **Exit code 0 — 0 Warning(s), 0 Error(s)**.
- `dotnet build src/Villsource.BuzMag.slnx` (Debug, all 87 projects): **Exit code 0 — 0 Warning(s), 0 Error(s)**.
- `dotnet run --file src/MigrationHelper.cs -- --list`: Discovered `ApprovalDbContext -> Approval`.
- `dotnet run --file src/MigrationHelper.cs -- Approval InitialApprovalSchema --non-interactive --yes`: **Exit code 0 — Done**.
  - Generated migration files under `src/Host/Villsource.BuzMag.Migrations.PostgreSQL/Approval/`:
    - `20261231032002_InitialApprovalSchema.cs`
    - `20261231032002_InitialApprovalSchema.Designer.cs`
    - `ApprovalDbContextModelSnapshot.cs`
  - Verified migration creates schema `approval` with tables:
    - `approval.ApprovalDocuments` (`Payload`/`ResultPayload` `jsonb`, `xmin` `xid` `rowVersion: true`, `TenantId` `varchar(64)`, audit/soft-delete columns, unique `(TenantId, ReferenceId)`, unique `(TenantId, Source, DocumentType, DocumentNo, AttemptNo)` filtered `"IsDeleted" = FALSE`, partial unique index `ux_approval_documents_active_source_doc` filtered `"Status" IN ('Submitted', 'InReview') AND "IsDeleted" = FALSE`, query indexes on `(TenantId, InitiatorUserId)`, `(TenantId, AnchorUserId)`, `(TenantId, AnchorPersonRefId)`, `(TenantId, WorkflowInstanceId)`)
    - `approval.ApprovalStages` (`ShortCircuitActions`/`AllowedActions` `jsonb`, `RequiredPercent` `numeric(5,2)`, `xmin` `xid` `rowVersion: true`, `TenantId` `varchar(64)`, unique `(TenantId, ReferenceId)`, unique `(ApprovalDocumentId, StageOrder)`, index `(ApprovalDocumentId, Status)`)
    - `approval.ApprovalReviews` (`ActionInput` `jsonb`, `xmin` `xid` `rowVersion: true`, `TenantId` `varchar(64)`, unique `(TenantId, ReferenceId)`, hot-path index `(TenantId, ReviewerUserId, Status, AssignedAtUtc)`, indexes `(ApprovalDocumentId, Status)`, `(ApprovalStageId, Status)`)
    - `approval.ApprovalLogs` (append-only — no `IsDeleted`/audit/`xmin`, `Data` `jsonb`, `TenantId` `varchar(64)`, unique `(ApprovalDocumentId, SequenceNo)`, index `(ApprovalDocumentId, OccurredAtUtc)`)
  - *Note*: The first `MigrationHelper.cs` invocation reported `Build failed` before `Villsource.BuzMag.Api` was compiled in Debug with the new module reference; running `dotnet build` on `Villsource.BuzMag.Api` succeeded with 0 warnings/errors and the immediate retry of `MigrationHelper.cs` completed cleanly.

---

## 2. Created / Modified Files List

### Created
- `src/VillsourceModules/Approval/Villsource.BuzMag.Approval/Villsource.BuzMag.Approval.csproj`
- `src/VillsourceModules/Approval/Villsource.BuzMag.Approval/AssemblyInfo.cs`
- `src/VillsourceModules/Approval/Villsource.BuzMag.Approval/ApprovalModule.cs`
- `src/VillsourceModules/Approval/Villsource.BuzMag.Approval/Constants/ApiTags.cs`
- `src/VillsourceModules/Approval/Villsource.BuzMag.Approval/Domain/ApprovalRules.cs`
- `src/VillsourceModules/Approval/Villsource.BuzMag.Approval/Domain/Events/ApprovalDomainEvents.cs`
- `src/VillsourceModules/Approval/Villsource.BuzMag.Approval/Domain/Documents/ApprovalDocument.cs`
- `src/VillsourceModules/Approval/Villsource.BuzMag.Approval/Domain/Documents/ApprovalStage.cs`
- `src/VillsourceModules/Approval/Villsource.BuzMag.Approval/Domain/Documents/ApprovalReview.cs`
- `src/VillsourceModules/Approval/Villsource.BuzMag.Approval/Domain/Documents/ApprovalLog.cs`
- `src/VillsourceModules/Approval/Villsource.BuzMag.Approval/Data/ApprovalDbContext.cs`
- `src/VillsourceModules/Approval/Villsource.BuzMag.Approval/Data/ApprovalDbInitializer.cs`
- `src/VillsourceModules/Approval/Villsource.BuzMag.Approval/Data/Configurations/ApprovalDocumentConfiguration.cs`
- `src/VillsourceModules/Approval/Villsource.BuzMag.Approval/Data/Configurations/ApprovalStageConfiguration.cs`
- `src/VillsourceModules/Approval/Villsource.BuzMag.Approval/Data/Configurations/ApprovalReviewConfiguration.cs`
- `src/VillsourceModules/Approval/Villsource.BuzMag.Approval/Data/Configurations/ApprovalLogConfiguration.cs`
- `src/Host/Villsource.BuzMag.Migrations.PostgreSQL/Approval/20261231032002_InitialApprovalSchema.cs`
- `src/Host/Villsource.BuzMag.Migrations.PostgreSQL/Approval/20261231032002_InitialApprovalSchema.Designer.cs`
- `src/Host/Villsource.BuzMag.Migrations.PostgreSQL/Approval/ApprovalDbContextModelSnapshot.cs`

### Modified
- `src/Villsource.BuzMag.slnx`
- `src/Host/Villsource.BuzMag.Api/Villsource.BuzMag.Api.csproj`
- `src/Host/Villsource.BuzMag.Api/Program.cs` (Mediator `o.Assemblies` pair + `moduleAssemblies`)
- `src/Host/Villsource.BuzMag.DbMigrator/Villsource.BuzMag.DbMigrator.csproj`
- `src/Host/Villsource.BuzMag.DbMigrator/Program.cs` (Mediator `o.Assemblies` pair + `moduleAssemblies`)
- `src/Host/Villsource.BuzMag.Migrations.PostgreSQL/Villsource.BuzMag.Migrations.PostgreSQL.csproj`

---

## 3. Domain & DbContext API Reference for Phase 3

### `ApprovalDbContext` (`Villsource.BuzMag.Approval.Data`)
- `public const string Schema = "approval";`
- `public DbSet<ApprovalDocument> ApprovalDocuments => Set<ApprovalDocument>();`
- `public DbSet<ApprovalStage> ApprovalStages => Set<ApprovalStage>();`
- `public DbSet<ApprovalReview> ApprovalReviews => Set<ApprovalReview>();`
- `public DbSet<ApprovalLog> ApprovalLogs => Set<ApprovalLog>();`

### Domain Events (`Villsource.BuzMag.Approval.Domain.Events`)
All inherit `FSH.Framework.Core.Domain.DomainEvent(Guid EventId, DateTimeOffset OccurredOnUtc, string? CorrelationId = null, string? TenantId = null)`:
1. `ApprovalDocumentSubmittedDomainEvent(Guid DocumentId, string DocumentRefId, int AttemptNo, string Source, string DocumentType, string DocumentNo, string? SourceDocumentRefId, string? SourceUrl, string Title, string AnchorPersonRefId, string? AnchorUserId, string? InitiatorPersonRefId, string InitiatorUserId, bool IsOnBehalf, string WorkflowDefinitionId, string WorkflowInstanceId, Guid EventId, DateTimeOffset OccurredOnUtc, string? CorrelationId = null, string? TenantId = null)`
2. `ApprovalReviewerAssignedDomainEvent(string DocumentRefId, string StageRefId, string ReviewRefId, string WorkflowInstanceId, string DocumentSource, string DocumentType, string DocumentNo, string ReviewerUserId, string Title, string Message, string? SourceUrl, Guid EventId, DateTimeOffset OccurredOnUtc, string? CorrelationId = null, string? TenantId = null)`
3. `ApprovalStatusChangedDomainEvent(string DocumentRefId, int AttemptNo, string WorkflowInstanceId, string DocumentSource, string DocumentType, string DocumentNo, string? SourceDocumentRefId, string? StageName, string BusinessStatus, string? ActorUserId, string? ActorPersonRefId, string? Comment, Guid EventId, DateTimeOffset OccurredOnUtc, string? CorrelationId = null, string? TenantId = null)`
4. `ApprovalDocumentCompletedDomainEvent(string DocumentRefId, int AttemptNo, string WorkflowInstanceId, string DocumentSource, string DocumentType, string DocumentNo, string? SourceDocumentRefId, string FinalOutcome, ApprovalDocumentStatus FinalStatus, string? FinalActorUserId, string? FinalActorPersonRefId, string? FinalComment, string? ResultPayloadJson, Guid EventId, DateTimeOffset OccurredOnUtc, string? CorrelationId = null, string? TenantId = null)`
5. `ApprovalNoticeRequestedDomainEvent(string DocumentRefId, string RecipientUserId, string Title, string Message, string? SourceUrl, Guid EventId, DateTimeOffset OccurredOnUtc, string? CorrelationId = null, string? TenantId = null)`

### `ApprovalDocument` (`Villsource.BuzMag.Approval.Domain.Documents`, `sealed partial`, `AggregateRoot<Guid>, IAuditableEntity, ISoftDeletable`)
- `public bool IsTerminal { get; }`
- `public IReadOnlyCollection<ApprovalStage> Stages { get; }`
- `public IReadOnlyCollection<ApprovalReview> Reviews { get; }`
- `public IReadOnlyCollection<ApprovalLog> Logs { get; }`
- `public static ApprovalDocument Submit(string source, string documentType, string documentNo, string? sourceDocumentRefId, string? sourceUrl, int attemptNo, string title, string anchorPersonRefId, string? anchorUserId, string? anchorName, string? initiatorPersonRefId, string initiatorUserId, string? initiatorName, bool isOnBehalf, JsonDocument payload, string workflowDefinitionId, string workflowInstanceId, DateTimeOffset submittedAtUtc)`
- `public ApprovalStage OpenStage(string stageName, string? instructions, ApprovalStageMode mode, int requiredCount, decimal? requiredPercent, JsonDocument? shortCircuitActions, JsonDocument? allowedActions, bool allowWithdrawal, string? bookmarkId, DateTimeOffset nowUtc, DateTimeOffset? dueAtUtc = null)`
- `public ApprovalReview AssignReviewer(ApprovalStage stage, ApproverTargetDto target, DateTimeOffset? dueAtUtc, DateTimeOffset nowUtc)`
- `public ApprovalLog AddComment(Guid? stageId, Guid? reviewId, string actorUserId, string? actorPersonRefId, string? actorName, string comment, DateTimeOffset nowUtc)`
- `public void SetBusinessStatus(string businessStatus, string? stageName, string? actorUserId, string? actorPersonRefId, string? comment, bool notifySource, DateTimeOffset nowUtc)`
- `public void Complete(string outcome, ApprovalDocumentStatus terminalStatus, string? actorUserId, string? actorPersonRefId, string? comment, JsonDocument? resultPayload, DateTimeOffset nowUtc)`
- `public void Withdraw(string actorUserId, string? actorPersonRefId, string? actorName, string? reason, DateTimeOffset nowUtc)`
- `public void Cancel(string? actorUserId, string? actorPersonRefId, string? actorName, string? reason, DateTimeOffset nowUtc)`
- `public void MarkFaulted(string? reason, DateTimeOffset nowUtc)`
- `public ApprovalLog AppendLog(ApprovalLogEventType eventType, DateTimeOffset nowUtc, Guid? stageId = null, Guid? reviewId = null, string? action = null, string? actorUserId = null, string? actorPersonRefId = null, string? actorName = null, string? onBehalfOfPersonRefId = null, string? comment = null, JsonDocument? data = null)`
- `public void RequestNotice(string recipientUserId, string title, string message)`

### `ApprovalStage` (`sealed`, `BaseEntity<Guid>`)
- `internal static ApprovalStage Create(...)` (invoked through `ApprovalDocument.OpenStage`)
- `public void UpdateAllowedActionsAndBookmark(JsonDocument mergedActions, string? bookmarkId)`
- `public void CompleteStage(string outcome, DateTimeOffset nowUtc)`
- `public void CancelStage(DateTimeOffset nowUtc)`
- `public void MarkExpired(DateTimeOffset nowUtc)`

### `ApprovalReview` (`sealed`, `BaseEntity<Guid>`)
- `internal static ApprovalReview Create(...)` (invoked through `ApprovalDocument.AssignReviewer`)
- `public void RecordDecision(string decision, bool isCustom, string? comment, JsonDocument? actionInput, string actorUserId, string? actorPersonRefId, DateTimeOffset nowUtc)`
- `public void SetBookmarkIdOverride(string? bookmarkIdOverride)`
- `public void MarkSuperseded(DateTimeOffset nowUtc)`
- `public void MarkReassigned(DateTimeOffset nowUtc)`
- `public void MarkExpired(DateTimeOffset nowUtc)`
- `public void MarkCancelled(DateTimeOffset nowUtc)`

### `ApprovalLog` (`sealed`, `BaseEntity<Guid>`)
- Immutable, append-only (no `ISoftDeletable`, no mutating methods).
- `internal static ApprovalLog Create(...)` (invoked through `ApprovalDocument.AppendLog` / domain methods).

---

## 4. Notes for Phase 3 Executor

1. **Aggregate Loading & `StageOrder` / `NextLogSequenceNo`**: Always `.Include(x => x.Stages)` when calling `OpenStage` (computes `StageOrder = _stages.Count + 1`) and `.Include(x => x.Stages).Include(x => x.Reviews)` when calling `Complete`, `Withdraw`, `Cancel`, or `MarkFaulted` so all pending stages/reviews are cancelled/superseded cleanly. `Logs` do not need to be loaded into memory to append new logs because `NextLogSequenceNo` is persisted on `ApprovalDocument` and monotonically incremented on each insert.
2. **Optimistic Concurrency (`xmin`)**: `ApprovalDocument`, `ApprovalStage`, and `ApprovalReview` all use PostgreSQL `xmin` (`IsRowVersion()`). Concurrent parallel reviewer submissions or simultaneous stage updates will throw `DbUpdateConcurrencyException`; Phase 3 services should handle retries or map conflicts to appropriate responses (409).
3. **Partial Unique Index Guard**: `ux_approval_documents_active_source_doc` enforces at most one non-deleted active (`Submitted` or `InReview`) approval document per `(TenantId, Source, DocumentType, DocumentNo)`. Handle PostgreSQL unique violation (`23505`) gracefully in `IApprovalService.SubmitAsync` to return a clean failure result.
4. **`JsonDocument` Ownership**: Domain factories/methods clone incoming `JsonDocument` instances via `JsonDocument.Parse(source.RootElement.GetRawText())` so callers can safely dispose request `JsonDocument` objects. Methods that replace `JsonDocument` properties (like `UpdateAllowedActionsAndBookmark`) intentionally do not dispose the previous `JsonDocument` instance while the entity is tracked by EF Core, avoiding `ObjectDisposedException` against EF Core's original-values snapshot.
5. **Finbuckle `TenantId` & `BaseDbContext`**: All four entities explicitly call `builder.IsMultiTenant()` and declare `TenantId` (`varchar(64)`, required) as the leading column in composite unique/query indexes. `ApprovalDbContext.OnModelCreating` calls `base.OnModelCreating(modelBuilder)` last so soft-delete (`ApprovalDocument` only) and tenant isolation filters remain active. Note that domain events raised on `ApprovalDocument` leave `TenantId = null` by default — Phase 3 outbox/domain-event publishers should populate `TenantId` from the active tenant context (`IMultiTenantContextAccessor<AppTenantInfo>`) when translating to integration events.
6. **`Villsource.CodeGen` Audit Fields**: `ApprovalDocument` is `sealed partial` so `EntityBoilerplateGenerator` generates `CreatedOnUtc`, `CreatedBy`, `LastModifiedOnUtc`, `LastModifiedBy`, `IsDeleted`, `DeletedOnUtc`, and `DeletedBy`. Do not hand-declare those properties.
7. **Module Registration**: `ApprovalModule` (`[assembly: FshModule(typeof(ApprovalModule), 910)]`) is already registered in all 4 host/migrator locations (`Api/Program.cs` and `DbMigrator/Program.cs`). Phase 3 only needs to register its services/outbox handlers inside `ApprovalModule.ConfigureServices`.
8. **Code Analysis (`TreatWarningsAsErrors`)**: `S3236` prohibits passing `paramName` literals explicitly to `ArgumentException.ThrowIfNullOrWhiteSpace` / `ArgumentNullException.ThrowIfNull` inside wrapper helpers. Throw `ArgumentException`/`ArgumentNullException` directly if forwarding `paramName`.

# Phase 2 of 6 — Domain Model, `ApprovalDbContext`, Host Wiring & PostgreSQL Migration

> **Execution Session Guide**
> - **Recommended Model & Effort**: **Gemini Helium (`High` effort)**
> - **Why**: Phase 2 scaffolds the `Villsource.BuzMag.Approval` runtime project, lean DDD aggregates (`ApprovalDocument`, `ApprovalStage`, `ApprovalReview`, `ApprovalLog`), EF Core PostgreSQL `jsonb` configurations, 4-place host/migrator registration, and EF migration generation via `src/MigrationHelper.cs`. Well-structured scaffolding + CLI execution fits Helium (`High`) with excellent token economy.
> - **Prior Phase Handoff Input**: **Read `docs/plans/approval/handoffs/phase-1-output.md` FIRST** to verify exact namespaces and enum/contract names from Phase 1.
> - **Required Handoff Output**: Must write `docs/plans/approval/handoffs/phase-2-output.md` before finishing.
> - **Testing Policy**: **Do NOT create any test projects or write unit/integration tests.** Verify via `dotnet build` and `src/MigrationHelper.cs`.

---

## 1. System & Architecture Overview (Read First)

You are implementing **Phase 2 of 6** of the **Approval Module** (`src/VillsourceModules/Approval`) in the **Villsource BuzMag** modular monolith (.NET 10, EF Core 10, PostgreSQL, Finbuckle Multitenancy, Mediator 3.x, Elsa 3.11.3, FullStackHero architecture).

### 1.1 Why Approval Owns Lean, Document- & Permission-Centric Persistence
- `ElsaModule` runs auto-retention policies deleting cancelled workflow instances after 7 days and finished instances after 30 days.
- Therefore, `ApprovalDbContext` (PostgreSQL schema **`approval`**) permanently stores the **business approval lifecycle** while keeping **minimal Elsa technical clutter** (only `WorkflowDefinitionId` + `WorkflowInstanceId` on `ApprovalDocument` and `BookmarkId` on `ApprovalStage` to control active runs):
  1. **`ApprovalDocument`** (Aggregate Root) — Submitted document metadata, source traceback (`Source`, `DocumentType`, `DocumentNo`, `SourceDocumentRefId`, `SourceUrl`, `AttemptNo`), ownership (`Anchor` owner vs. `Initiator` submitter + `IsOnBehalf`), `Payload` (`JsonDocument` `jsonb`), current status/stage, and final `ResultPayload` (`JsonDocument?` `jsonb`).
  2. **`ApprovalStage`** — Sequential step (`StageOrder = 1, 2...`) supporting both **sequential single-approver steps** (PO/PR Manager → Finance) and **concurrent no-queue parallel steps** (Project Document where 2+ reviewers see, comment, and act simultaneously), plus persisted `AllowedActions` (`JsonDocument` `jsonb` with custom UI button metadata).
  3. **`ApprovalReview`** — Individual reviewer assignment on a stage (`ReviewerUserId`, `ReviewerPersonRefId`, `Status = Pending | Reviewed | Superseded | ...`, `Decision`, `Comment`, `ActionInput` `jsonb`). **This table is the API's authority for checking whether a caller has permission to act on a document.**
  4. **`ApprovalLog`** — Append-only immutable transaction ledger (never soft-deleted, never mutated).

### 1.2 Non-Negotiable FSH Golden Rules
1. **Module Boundaries**: `Villsource.BuzMag.Approval` may only reference `.Contracts` assemblies of other modules (`Elsa.Contracts`, `People.Contracts`, `Organization.Contracts`, `MasterData.Contracts`) + `BuildingBlocks` + `Core` (`Villsource.Tool.UniqueKey`). Never reference another module's runtime `.csproj`.
2. **Four-Place Registration**: Registering `ApprovalModule` MUST touch **all four** places:
   - `src/Host/Villsource.BuzMag.Api/Program.cs`: Mediator `o.Assemblies` (`typeof(ApprovalContractsMarker)`, `typeof(ApprovalModule)`) **and** `moduleAssemblies` (`typeof(ApprovalModule).Assembly`).
   - `src/Host/Villsource.BuzMag.DbMigrator/Program.cs`: Identical Mediator `o.Assemblies` pair **and** `moduleAssemblies` entry.
3. **Tenant Isolation Default-ON**: `ApprovalDbContext` inherits `BaseDbContext` and **MUST call `base.OnModelCreating(modelBuilder)` LAST** after `HasDefaultSchema("approval")` and `ApplyConfigurationsFromAssembly(...)`.
4. **Always use `src/MigrationHelper.cs`**: Never invoke `dotnet ef migrations add` directly.
5. **Do NOT modify `src/BuildingBlocks`**, and **do NOT write tests**.

---

## 2. Phase 2 Scope & Guardrails

### In Scope
1. Read `docs/plans/approval/handoffs/phase-1-output.md`.
2. Create `src/VillsourceModules/Approval/Villsource.BuzMag.Approval/Villsource.BuzMag.Approval.csproj` and add it to `src/Villsource.BuzMag.slnx`, `Villsource.BuzMag.Api.csproj`, `Villsource.BuzMag.DbMigrator.csproj`, and `Villsource.BuzMag.Migrations.PostgreSQL.csproj`.
3. Implement Domain Events and Entities (`ApprovalDocument`, `ApprovalStage`, `ApprovalReview`, `ApprovalLog`) with rich DDD invariants.
4. Implement `ApprovalDbContext`, `ApprovalDbInitializer`, and EF Core `IEntityTypeConfiguration<T>` classes (with `jsonb` columns, `xmin` optimistic concurrency, composite indexes, and PostgreSQL partial unique index preventing duplicate active workflows per document).
5. Implement `ApprovalModule : IModule` (`[assembly: FshModule(typeof(ApprovalModule), 910)]`) and wire all 4 host/migrator registration points.
6. Generate the initial PostgreSQL migration under `src/Host/Villsource.BuzMag.Migrations.PostgreSQL/Approval/` using `src/MigrationHelper.cs`.

### Out of Scope (Do NOT Touch in Phase 2)
- Do **not** implement `ApprovalService`, `ApproverResolverService`, `ApprovalRuntimeBridge`, or Outbox publishers yet (those are Phase 3; do not register unimplemented interfaces in `ApprovalModule` yet so DI remains 100% valid).
- Do **not** create `Villsource.BuzMag.Approval.Workflows` (Phase 4) or HTTP endpoints (Phase 5).

---

## 3. Detailed Step-by-Step Implementation Instructions

### Step 2.1 — Create `Villsource.BuzMag.Approval.csproj` & Add Project References

Inspect `src/VillsourceModules/People/Villsource.BuzMag.People/Villsource.BuzMag.People.csproj` and `src/VillsourceModules/Leave/Villsource.BuzMag.Leave/Villsource.BuzMag.Leave.csproj` first to match exact analyzer/package conventions.

Create `src/VillsourceModules/Approval/Villsource.BuzMag.Approval/Villsource.BuzMag.Approval.csproj`:

```xml
<Project Sdk="Microsoft.NET.Sdk">

  <PropertyGroup>
    <TargetFramework>net10.0</TargetFramework>
    <ImplicitUsings>enable</ImplicitUsings>
    <Nullable>enable</Nullable>
    <RootNamespace>Villsource.BuzMag.Approval</RootNamespace>
    <AssemblyName>Villsource.BuzMag.Approval</AssemblyName>
    <InterceptorsNamespaces>$(InterceptorsNamespaces);Microsoft.AspNetCore.OpenApi.Generated</InterceptorsNamespaces>
  </PropertyGroup>

  <ItemGroup>
    <ProjectReference Include="..\..\..\BuildingBlocks\Eventing\Eventing.csproj" />
    <ProjectReference Include="..\..\..\BuildingBlocks\Persistence\Persistence.csproj" />
    <ProjectReference Include="..\..\..\BuildingBlocks\Web\Web.csproj" />
    <ProjectReference Include="..\..\Core\Villsource.Tool.UniqueKey\Villsource.Tool.UniqueKey.csproj" />
    <ProjectReference Include="..\..\Elsa\Villsource.BuzMag.Elsa.Contracts\Villsource.BuzMag.Elsa.Contracts.csproj" />
    <ProjectReference Include="..\..\MasterData\Villsource.BuzMag.MasterData.Contracts\Villsource.BuzMag.MasterData.Contracts.csproj" />
    <ProjectReference Include="..\..\Organization\Villsource.BuzMag.Organization.Contracts\Villsource.BuzMag.Organization.Contracts.csproj" />
    <ProjectReference Include="..\..\People\Villsource.BuzMag.People.Contracts\Villsource.BuzMag.People.Contracts.csproj" />
    <ProjectReference Include="..\Villsource.BuzMag.Approval.Contracts\Villsource.BuzMag.Approval.Contracts.csproj" />
  </ItemGroup>

  <ItemGroup>
    <ProjectReference Include="..\..\Core\Villsource.CodeGen\Villsource.CodeGen.csproj"
                      OutputItemType="Analyzer"
                      PrivateAssets="all"
                      ReferenceOutputAssembly="false" />
  </ItemGroup>

  <ItemGroup>
    <PackageReference Include="Riok.Mapperly" />
  </ItemGroup>

</Project>
```

Add `Villsource.BuzMag.Approval.csproj` to:
1. `src/Villsource.BuzMag.slnx` under `/VillsourceModules/Approval/`.
2. `src/Host/Villsource.BuzMag.Api/Villsource.BuzMag.Api.csproj` (reference both `Approval.Contracts` and `Approval`).
3. `src/Host/Villsource.BuzMag.DbMigrator/Villsource.BuzMag.DbMigrator.csproj` (reference both `Approval.Contracts` and `Approval`).
4. `src/Host/Villsource.BuzMag.Migrations.PostgreSQL/Villsource.BuzMag.Migrations.PostgreSQL.csproj` (reference both `Approval.Contracts` and `Approval`).

Create `AssemblyInfo.cs` in `Villsource.BuzMag.Approval`:
```csharp
using FSH.Framework.Web.Modules;
using Villsource.BuzMag.Approval;

[assembly: FshModule(typeof(ApprovalModule), 910)]
```

---

### Step 2.2 — Implement Domain Events (`Domain/Events/ApprovalDomainEvents.cs`)

Inspect `src/BuildingBlocks/Core/Domain/DomainEvent.cs` (and `src/VillsourceModules/People/Villsource.BuzMag.People` domain events) to match `DomainEvent` base record properties (`Guid EventId`, `DateTimeOffset OccurredOnUtc`, `string? TenantId`, `string? CorrelationId`).

Define internal/public sealed domain event records inheriting `DomainEvent`:
1. `ApprovalDocumentSubmittedDomainEvent`
2. `ApprovalReviewerAssignedDomainEvent` (carries everything needed to build `ApprovalReviewerAssignedIntegrationEvent` in Phase 3)
3. `ApprovalStatusChangedDomainEvent` (carries everything needed for `ApprovalStatusChangedIntegrationEvent`)
4. `ApprovalDocumentCompletedDomainEvent` (carries everything needed for `ApprovalCompletedIntegrationEvent`)
5. `ApprovalNoticeRequestedDomainEvent` (carries everything needed for `ApprovalNoticeRequestedIntegrationEvent`)

---

### Step 2.3 — Implement Lean Domain Entities (`Domain/`)

1. **`Domain/ApprovalRules.cs`**:
   - Max length constants (`MaxRefIdLength = 64`, `MaxSourceLength = 64`, `MaxDocTypeLength = 64`, `MaxDocNoLength = 128`, `MaxUrlLength = 512`, `MaxTitleLength = 256`, `MaxActorIdLength = 128`, `MaxActorNameLength = 256`, `MaxStatusLength = 64`, `MaxStageNameLength = 128`, `MaxActionLength = 128`, `MaxCommentLength = 4000`, `MaxWorkflowIdLength = 256`).

2. **`Domain/Documents/ApprovalDocument.cs`** (`public sealed class ApprovalDocument : AggregateRoot<Guid>, IAuditableEntity, ISoftDeletable`):
   - Properties (private setters):
     - `ReferenceId` (`string`, initialized via `VillsourceId.Key`)
     - `Source`, `DocumentType`, `DocumentNo`, `SourceDocumentRefId`, `SourceUrl`, `AttemptNo` (`int`)
     - `Title`
     - `AnchorPersonRefId`, `AnchorUserId`, `AnchorName`
     - `InitiatorPersonRefId`, `InitiatorUserId`, `InitiatorName`, `IsOnBehalf` (`bool`)
     - `Payload` (`JsonDocument` — owned clone of submitted payload)
     - `Status` (`ApprovalDocumentStatus`), `BusinessStatus` (`string?`), `CurrentStageName` (`string?`)
     - `FinalOutcome` (`string?`), `FinalActorUserId` (`string?`), `FinalActorPersonRefId` (`string?`), `FinalComment` (`string?`), `ResultPayload` (`JsonDocument?`)
     - `WorkflowDefinitionId` (`string`), `WorkflowInstanceId` (`string`)
     - `SubmittedAtUtc` (`DateTimeOffset`), `CompletedAtUtc` (`DateTimeOffset?`)
     - `NextLogSequenceNo` (`int`, starts at 1 — monotonic sequence generator for `ApprovalLog` entries!)
     - Navigations: `IReadOnlyCollection<ApprovalStage> Stages`, `IReadOnlyCollection<ApprovalReview> Reviews`, `IReadOnlyCollection<ApprovalLog> Logs`
   - Rich Domain Methods:
     - `public static ApprovalDocument Submit(...)` — Validates required strings, clones `JsonDocument`, sets `Status = ApprovalDocumentStatus.Submitted`, appends `Submitted` `ApprovalLog`, raises `ApprovalDocumentSubmittedDomainEvent`.
     - `public bool IsTerminal => Status is ApprovalDocumentStatus.Approved or ApprovalDocumentStatus.Rejected or ApprovalDocumentStatus.Returned or ApprovalDocumentStatus.Withdrawn or ApprovalDocumentStatus.Cancelled or ApprovalDocumentStatus.Faulted;`
     - `public ApprovalStage OpenStage(...)` — Ensures `!IsTerminal`, transitions `Status` to `InReview`, sets `CurrentStageName`, creates `ApprovalStage` (`StageOrder = _stages.Count + 1`), appends `StageOpened` `ApprovalLog`.
     - `public ApprovalReview AssignReviewer(ApprovalStage stage, ApproverTargetDto target, DateTimeOffset? dueAtUtc, DateTimeOffset nowUtc)` — Creates `ApprovalReview` (`Status = Pending`), appends `ReviewerAssigned` `ApprovalLog`, raises `ApprovalReviewerAssignedDomainEvent`.
     - `public ApprovalLog AddComment(Guid? stageId, Guid? reviewId, string actorUserId, string? actorPersonRefId, string? actorName, string comment, DateTimeOffset nowUtc)` — Appends `Commented` `ApprovalLog`.
     - `public void SetBusinessStatus(string businessStatus, string? stageName, string? actorUserId, string? actorPersonRefId, string? comment, bool notifySource, DateTimeOffset nowUtc)` — Updates `BusinessStatus` (and `CurrentStageName` if provided), appends `StatusChanged` `ApprovalLog`, and if `notifySource` raises `ApprovalStatusChangedDomainEvent`.
     - `public void Complete(string outcome, ApprovalDocumentStatus terminalStatus, string? actorUserId, string? actorPersonRefId, string? comment, JsonDocument? resultPayload, DateTimeOffset nowUtc)` — Idempotent if already terminal; cancels/supersedes any remaining `Pending` stages/reviews; sets `Status = terminalStatus`, `FinalOutcome = outcome`, `FinalComment = comment`, `ResultPayload = resultPayload`, `CompletedAtUtc = nowUtc`, `CurrentStageName = null`; appends `Completed` `ApprovalLog`; raises `ApprovalDocumentCompletedDomainEvent`.
     - `public void Withdraw(string actorUserId, string? actorPersonRefId, string? actorName, string? reason, DateTimeOffset nowUtc)` — Ensures `!IsTerminal`, cancels open stages/reviews, marks `Status = Withdrawn`, `FinalOutcome = "Withdrawn"`, appends `Withdrawn` `ApprovalLog`, raises `ApprovalDocumentCompletedDomainEvent`.
     - `public void MarkFaulted(string? reason, DateTimeOffset nowUtc)` — Safety-net transition to `Faulted` if Elsa faults unexpectedly; cancels open stages/reviews, appends `Faulted` `ApprovalLog`, raises `ApprovalDocumentCompletedDomainEvent`.

3. **`Domain/Documents/ApprovalStage.cs`** (`public sealed class ApprovalStage : BaseEntity<Guid>`):
   - Properties: `ReferenceId` (`VillsourceId.Key`), `ApprovalDocumentId`, `StageOrder`, `StageName`, `Instructions`, `Mode` (`ApprovalStageMode`), `RequiredCount` (`int`), `RequiredPercent` (`decimal?`), `ShortCircuitActions` (`JsonDocument`), `AllowedActions` (`JsonDocument` — JSON array of `ApprovalActionDefinitionDto`), `AllowWithdrawal` (`bool`), `Status` (`ApprovalStageStatus`), `Outcome` (`string?`), `BookmarkId` (`string?`), `OpenedAtUtc`, `DueAtUtc`, `CompletedAtUtc`.
   - Methods: `UpdateAllowedActionsAndBookmark(JsonDocument mergedActions, string? bookmarkId)` (supports `StateMachine` `WaitAction` triggers registering transition buttons onto an open stage!), `CompleteStage(string outcome, DateTimeOffset nowUtc)`, `CancelStage(DateTimeOffset nowUtc)`, `MarkExpired(DateTimeOffset nowUtc)`.

4. **`Domain/Documents/ApprovalReview.cs`** (`public sealed class ApprovalReview : BaseEntity<Guid>`):
   - Properties: `ReferenceId` (`VillsourceId.Key`), `ApprovalDocumentId`, `ApprovalStageId`, `ReviewerUserId`, `ReviewerPersonRefId`, `ReviewerName`, `ResolvedByRule`, `DelegatedFromPersonRefId`, `DelegatedFromName`, `Status` (`ApprovalReviewStatus`), `Decision` (`string?`), `IsCustomAction` (`bool`), `Comment` (`string?`), `ActionInput` (`JsonDocument?`), `ActionedByUserId` (`string?`), `ActionedByPersonRefId` (`string?`), `BookmarkIdOverride` (`string?` — optional per-action bookmark ID when `WaitAction` binds distinct transition bookmarks in `StateMachine`), `AssignedAtUtc`, `DueAtUtc`, `ReviewedAtUtc`.
   - Methods: `RecordDecision(string decision, bool isCustom, string? comment, JsonDocument? actionInput, string actorUserId, string? actorPersonRefId, DateTimeOffset nowUtc)`, `MarkSuperseded(DateTimeOffset nowUtc)`, `MarkReassigned(DateTimeOffset nowUtc)`, `MarkExpired(DateTimeOffset nowUtc)`, `MarkCancelled(DateTimeOffset nowUtc)`.

5. **`Domain/Documents/ApprovalLog.cs`** (`public sealed class ApprovalLog : BaseEntity<Guid>` — **NOT `ISoftDeletable`**):
   - Immutable append-only properties: `ApprovalDocumentId`, `ApprovalStageId` (`Guid?`), `ApprovalReviewId` (`Guid?`), `SequenceNo` (`int`), `EventType` (`ApprovalLogEventType`), `Action` (`string?`), `ActorUserId` (`string?`), `ActorPersonRefId` (`string?`), `ActorName` (`string?`), `OnBehalfOfPersonRefId` (`string?`), `Comment` (`string?`), `Data` (`JsonDocument?`), `OccurredAtUtc` (`DateTimeOffset`).

---

### Step 2.4 — Implement `ApprovalDbContext`, EF Configurations & `ApprovalDbInitializer`

1. **`Data/ApprovalDbContext.cs`**:
   ```csharp
   public sealed class ApprovalDbContext(
       IMultiTenantContextAccessor<AppTenantInfo> multiTenantContextAccessor,
       DbContextOptions<ApprovalDbContext> options,
       IOptions<DatabaseOptions> settings,
       IHostEnvironment environment)
       : BaseDbContext(multiTenantContextAccessor, options, settings, environment)
   {
       public const string Schema = "approval";

       public DbSet<ApprovalDocument> ApprovalDocuments => Set<ApprovalDocument>();
       public DbSet<ApprovalStage> ApprovalStages => Set<ApprovalStage>();
       public DbSet<ApprovalReview> ApprovalReviews => Set<ApprovalReview>();
       public DbSet<ApprovalLog> ApprovalLogs => Set<ApprovalLog>();

       protected override void OnModelCreating(ModelBuilder modelBuilder)
       {
           ArgumentNullException.ThrowIfNull(modelBuilder);
           modelBuilder.HasDefaultSchema(Schema);
           modelBuilder.ApplyConfigurationsFromAssembly(typeof(ApprovalDbContext).Assembly);
           // MUST run LAST so BaseDbContext applies tenant isolation + soft-delete filters across all entities.
           base.OnModelCreating(modelBuilder);
       }
   }
   ```

2. **`Data/Configurations/*.cs`** (`ApprovalDocumentConfiguration`, `ApprovalStageConfiguration`, `ApprovalReviewConfiguration`, `ApprovalLogConfiguration`):
   - Store enums as strings (`.HasConversion<string>().HasMaxLength(64)`).
   - Map `JsonDocument` / `JsonDocument?` properties with `.HasColumnType("jsonb")`.
   - Configure PostgreSQL `xmin` concurrency token (`builder.Property<uint>("xmin").IsRowVersion();`) on `ApprovalDocument`, `ApprovalStage`, and `ApprovalReview`.
   - Indexes on `ApprovalDocument`:
     - Unique `(TenantId, ReferenceId)` (note: inspect how `LeaveRequestConfiguration.cs` or `People` configurations declare tenant-scoped indexes — remember Finbuckle adds `"TenantId"` shadow or explicit property via `IsMultiTenant()`, so check an existing configuration in `src/VillsourceModules/Leave/Villsource.BuzMag.Leave/Data/Configurations/LeaveRequestConfiguration.cs` first to match the exact index convention!).
     - Unique `(Source, DocumentType, DocumentNo, AttemptNo)` (with soft-delete filter / tenant scope matching `Leave`).
     - Partial unique index preventing two concurrent active workflows on the same document (`Status IN ('Submitted', 'InReview') AND NOT IsDeleted`).
     - List query indexes: `InitiatorUserId`, `AnchorUserId`, `AnchorPersonRefId`, `WorkflowInstanceId`.
   - Indexes on `ApprovalReview`:
     - `(ReviewerUserId, Status, AssignedAtUtc)` for sub-millisecond `GET /inbox` and API permission lookups!
     - `(ApprovalDocumentId, Status)` and `(ApprovalStageId, Status)`.
   - Indexes on `ApprovalLog`:
     - `(ApprovalDocumentId, SequenceNo)` unique.

3. **`Data/ApprovalDbInitializer.cs`**:
   - Match `LeaveDbInitializer.cs` (`MigrateAsync` applies pending EF migrations on `ApprovalDbContext`; `SeedAsync` is a clean no-op).

---

### Step 2.5 — Implement `ApprovalModule` & Wire All 4 Registration Locations

1. **`Constants/ApiTags.cs`**: `public const string Approvals = "Approvals";`
2. **`ApprovalModule.cs`**:
   - Register `PermissionConstants.Register(ApprovalPermissions.All);`
   - `builder.Services.AddHeroDbContext<ApprovalDbContext>();`
   - `builder.Services.AddScoped<IDbInitializer, ApprovalDbInitializer>();`
   - `builder.Services.AddValidatorsFromAssembly(typeof(ApprovalModule).Assembly, ServiceLifetime.Singleton);`
   - `builder.Services.AddHealthChecks().AddDbContextCheck<ApprovalDbContext>(name: "db:approval", failureStatus: HealthStatus.Unhealthy);`
   - `MapEndpoints`: set up versioned route group `api/v{version:apiVersion}/approvals` (endpoints will attach here in Phase 5).

3. **Four-Place Host & Migrator Registration**:
   - Update `src/Host/Villsource.BuzMag.Api/Program.cs`:
     - Add `typeof(Villsource.BuzMag.Approval.Contracts.ApprovalContractsMarker)` and `typeof(Villsource.BuzMag.Approval.ApprovalModule)` to `AddMediator` `o.Assemblies`.
     - Add `typeof(Villsource.BuzMag.Approval.ApprovalModule).Assembly` to `moduleAssemblies`.
   - Update `src/Host/Villsource.BuzMag.DbMigrator/Program.cs`:
     - Add the exact same two Mediator markers and `moduleAssemblies` entry.

---

### Step 2.6 — Generate EF Core PostgreSQL Migration via `MigrationHelper.cs`

Run:
```powershell
dotnet run --file src/MigrationHelper.cs -- --list
dotnet run --file src/MigrationHelper.cs -- Approval InitialApprovalSchema --non-interactive --yes
```
Verify the generated migration and `ApprovalDbContextModelSnapshot.cs` appear under `src/Host/Villsource.BuzMag.Migrations.PostgreSQL/Approval/`.

---

## 4. Verification Commands (Must Pass with 0 Warnings, 0 Errors)

```powershell
dotnet build src/Villsource.BuzMag.slnx
```
Confirm `0 Warning(s)` and `0 Error(s)`.

---

## 5. Mandatory Handoff Output File (`docs/plans/approval/handoffs/phase-2-output.md`)

Before ending your session, create `docs/plans/approval/handoffs/phase-2-output.md` containing:
1. **Build & Migration Status**: `dotnet build` result + exact generated migration filename in `Migrations.PostgreSQL/Approval/`.
2. **Created / Modified Files List**: Every touched file path.
3. **Domain & DbContext API Reference for Phase 3**:
   - Exact factory and domain method signatures on `ApprovalDocument`, `ApprovalStage`, `ApprovalReview`, `ApprovalLog`, and all 5 `DomainEvent` records.
   - Exact `DbSet` property names on `ApprovalDbContext`.
4. **Notes for Phase 3 Executor**: Any concurrency, `JsonDocument` ownership, or Finbuckle `TenantId` details Phase 3 services should respect.

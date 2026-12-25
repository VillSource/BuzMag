# Villsource.BuzMag.MasterData — Architecture & Specification

> **Status:** Phase 1 Implemented  
> **Module Order:** `1900` (loads before `Organization` `2000` and `People` `2050`)  
> **Database Schema:** `masterdata` (PostgreSQL, tenant-isolated via `BaseDbContext`)  
> **Base API Route:** `/api/v1/master-data`

---

## 1. Bounded Context & Ownership

`Villsource.BuzMag.MasterData` is the single source of truth for **slow-changing, tenant-configurable reference data** shared across all BuzMag ERP modules.

| Domain Data | Owner Module | Notes |
|---|---|---|
| Currencies, Exchange Rates, Countries, Regions, UoMs & Conversions, Tax Codes, Payment Terms, Payment Methods, Number Sequences | **`MasterData`** | Tenant-isolated & auto-seeded per tenant |
| Legal Entities, Tax Branches, Org Units, Cost Centers, Positions, Job Grades/Families, DocumentType Registry | `Organization` | `MasterData` registers ERP `DocumentTypeConstants` (`QT`, `SO`, `DO`, `INV`, `CN`, `DN`, `PR`, `PO`, `GR`, `BILL`, `PV`, `RV`, `JV`) |
| Persons, Work Relationships, Assignments | `People` | Uses `MasterData` number sequences (`PA`, `TRF`, `PRM`, `TRM`) |
| Products, Brands, Categories | `Catalog` | References `MasterData` UoM / Tax / Currency codes |
| Users, Roles, Permissions | `Identity` | Platform authentication & RBAC |
| Tenants, SaaS Plans & Platform Billing | `Multitenancy` / `Billing` | SaaS platform concerns (separate from ERP customer invoicing) |

### Module Boundary Rules
- External modules reference **only** `Villsource.BuzMag.MasterData.Contracts` (DTOs, SmartEnums, `v1` commands/queries, integration events, and DI service interfaces).
- Never reference `Villsource.BuzMag.MasterData` runtime directly from another module.

---

## 2. Tenant Configurability & Seeding Lifecycle

All 11 entities in `MasterDataDbContext` are **tenant-isolated** via `BaseDbContext` (no read-only `IGlobalEntity` lock-out), so every tenant admin can:
- Activate / deactivate records (e.g., disable unused currencies or countries).
- Designate defaults (`IsBaseCurrency`, `IsDefault`, `IsDefaultForDocumentType`).
- Adjust rounding rules, decimal places, tax GL account hooks, payment term cutoffs, and document number formats/reset loops.
- Add custom tenant records alongside system-seeded defaults.

System-seeded rows carry `IsSystemSeeded = true`, which prevents accidental hard-deletion while allowing activation toggling and customization. Missing defaults can be restored anytime via `POST /api/v1/master-data/admin/seed-defaults`.

---

## 3. Data Dictionary (`masterdata` schema)

Every entity inherits `BaseEntity<Guid>, IAuditableEntity, ISoftDeletable` (except `NumberSequenceCounter`, which is operational bucket state without soft-delete), uses `Guid.CreateVersion7()` for `Id`, and exposes a unique `ReferenceId` (`VillsourceId.Key`). All unique code indexes filter `WHERE "IsDeleted" = FALSE`.

| Table | Purpose | Key Unique Indexes | Precision / Special Types |
|---|---|---|---|
| `Currencies` | ISO 4217 currencies & rounding | `ReferenceId`, `Code` | `CashRoundingIncrement` `numeric(9,4)`, `RoundingMode` SmartEnum |
| `ExchangeRates` | Dated conversion rates | `ReferenceId`, `(BaseCurrencyId, TargetCurrencyId, RateType, EffectiveDate)` | `Rate` `numeric(18,8)`, `ExchangeRateType` SmartEnum |
| `Countries` | ISO 3166 countries & postal rules | `ReferenceId`, `Alpha2Code`, `Alpha3Code` | Bilingual `Name` / `InternationalName` |
| `Regions` | Provinces / states / districts (hierarchical) | `ReferenceId`, `(CountryId, Code)` | `RegionType` SmartEnum, self-ref `ParentRegionId` |
| `UnitsOfMeasure` | Measurement units by dimension | `ReferenceId`, `Code` | `UomDimension`, `RoundingMode` SmartEnums |
| `UomConversions` | Conversion factors (direct, inverse, 2-hop) | `ReferenceId`, `(FromUomId, ToUomId)` | `Factor` `numeric(18,8)` |
| `TaxCodes` | VAT, GST, WHT, SBT, Exempt | `ReferenceId`, `Code` | `Rate` `numeric(9,4)`, `TaxType`, `RoundingMode` SmartEnums |
| `PaymentTerms` | Due date & early-payment discount rules | `ReferenceId`, `Code` | `DiscountPercent` `numeric(5,2)`, `EndOfMonth`, `CutoffDayOfMonth` |
| `PaymentMethods` | Settlement channels & validation flags | `ReferenceId`, `Code` | `SurchargePercent` `numeric(5,2)`, `PaymentMethodCategory` SmartEnum |
| `NumberSequenceRules` | Dynamic document numbering rules | `ReferenceId`, `Code` | `SequenceResetPolicy`, `SequenceOverflowPolicy` SmartEnums |
| `NumberSequenceCounters` | Atomic per-scope / per-period running counters | `ReferenceId`, `(TenantId, RuleId, ScopeBucketKey, PeriodBucketKey)` | Supports PostgreSQL `ON CONFLICT DO UPDATE RETURNING` |

---

## 4. `NumberSequenceGeneratorService` Specification

### Two-Table Architecture
- **`NumberSequenceRules`**: Admin-configured rules defining format template, reset loop, timezone, fiscal calendar start month, start number, increment, padding, overflow policy, and scope partitioning.
- **`NumberSequenceCounters`**: Narrow counter state keyed by `(TenantId, RuleId, ScopeBucketKey, PeriodBucketKey)`.
  - Guarantees **backdated document safety** (generating a `2026-12` document in `2027-01` increments `M:2026-12`, never resetting `M:2027-01`).
  - Minimizes row lock contention (only the specific counter bucket row is touched).

### Rule Specificity Precedence
When `SequenceRuleCode` is not explicitly provided:
1. **Score 4:** Exact `LegalEntityRefId` + exact `ScopeCode`
2. **Score 3:** Exact `LegalEntityRefId` + `ScopeCode IS NULL`
3. **Score 2:** `LegalEntityRefId IS NULL` + exact `ScopeCode`
4. **Score 1:** Tenant default (`LegalEntityRefId IS NULL`, `ScopeCode IS NULL`, `IsDefaultForDocumentType = true`)

### Reset Policies (`SequenceResetPolicy`)
Evaluated in the rule's configured IANA **`TimeZoneId`** (default `Asia/Bangkok`):

| Key | Reset Loop | Example Bucket (`2026-12-25`) |
|---|---|---|
| `NEVER` | Continuous, never resets | `GLOBAL` |
| `YEARLY` | Every January 1 | `Y:2026` |
| `FISCAL_YEARLY` | 1st day of `FiscalYearStartMonth` | `FY:2026` (or `FY:2027` if FY starts Oct) |
| `HALF_YEARLY` | Jan 1 & Jul 1 (or fiscal H1/H2 when `UseFiscalCalendarForSubPeriods = true`) | `HY:2026-H2` / `FHY:2027-H1` |
| `QUARTERLY` | Q1–Q4 (calendar or fiscal) | `Q:2026-Q4` / `FQ:2027-Q1` |
| `MONTHLY` | 1st of every month | `M:2026-12` |
| `WEEKLY` | Every `ResetDayOfWeek` (ISO-8601 when Monday) | `W:2026-W52` |
| `DAILY` | Every local midnight (`00:00`) | `D:2026-12-25` |

### Supported Format Template Tokens
- **Sequence:** `{SEQ}`, `{SEQ:N}` (`N = 1..16`)
- **Static / Context:** `{PREFIX}`, `{SUFFIX}`, `{DOC}`, `{LE}`, `{SCOPE}` / `{BRANCH}`
- **Gregorian Date:** `{YYYY}`, `{YY}`, `{MM}`, `{DD}`, `{DDD}`
- **Buddhist Era (Thai):** `{BE_YYYY}`, `{BE_YY}`
- **Fiscal Calendar:** `{FY_YYYY}`, `{FY_YY}`, `{FY_BE_YYYY}`, `{FY_BE_YY}`, `{FH}`, `{FQ}`
- **Calendar Sub-Period:** `{H}`, `{Q}`
- **ISO Week:** `{ISO_YYYY}`, `{ISO_YY}`, `{WW}`

### Concurrency Model
On PostgreSQL (`Npgsql`), allocation runs a single atomic round-trip:
```sql
INSERT INTO masterdata."NumberSequenceCounters" (...)
VALUES (...)
ON CONFLICT ("TenantId", "RuleId", "ScopeBucketKey", "PeriodBucketKey")
DO UPDATE SET
    "LastValue" = masterdata."NumberSequenceCounters"."LastValue" + @totalDelta,
    "AllocatedCount" = masterdata."NumberSequenceCounters"."AllocatedCount" + @count,
    "LastGeneratedOnUtc" = @nowUtc
RETURNING "LastValue";
```
If `MaxNumber` is exceeded and `OverflowPolicy == THROW`, the transaction rolls back and returns `409 Conflict`.

### Legacy Counter Migration
To continue numbering from an existing ERP system, call:
`PUT /api/v1/master-data/number-sequences/{ruleRefId}/counters/seed`
with `{ scopeBucketKey, periodBucketKey, lastValue }`.

---

## 5. Cross-Module Integration Cookbook

Inject interfaces from `Villsource.BuzMag.MasterData.Contracts.Services`:

```csharp
// 1. Allocate a document number atomically
var docNo = await numberGenerator.GenerateNextAsync(
    new NumberGenerationRequest(
        DocumentTypeCode: "INV",
        ReferenceTimestamp: issueTimestamp,
        LegalEntityRefId: legalEntityRefId,
        LegalEntityCode: "BUZMAG",
        ScopeCode: "00000"),
    cancellationToken);

// 2. Convert currency (supports direct + inverse rate fallback)
var fx = await currencyExchange.ConvertAsync(amount, "USD", "THB", issueDate, "SPOT", cancellationToken);

// 3. Convert UoM (supports direct, inverse, and 2-hop base unit)
var qty = await uomConversion.ConvertAsync(2m, "DOZ", "PCS", cancellationToken);

// 4. Calculate tax (VAT exclusive, VAT inclusive, WHT, Exempt)
var tax = await taxCalculator.CalculateAsync("VAT7", subtotal, cancellationToken: cancellationToken);

// 5. Compute payment due date & early discount schedule
var schedule = await paymentTermCalculator.CalculateScheduleAsync("2_10_NET30", issueDate, total, cancellationToken);
```

> **Snapshot Rule:** Transactional modules (Sales, Procurement, Accounting, Inventory) should store both the MasterData `ReferenceId`/`Code` **and** the resolved snapshot value (`FormattedNumber`, `EffectiveRate`, `TaxRate`, `DueDate`) at posting time so future master-data edits never alter historical documents.

---

## 6. API Endpoints & Lookup Reference

All endpoints live under **`/api/v1/master-data`**:

- **Admin:** `POST /admin/seed-defaults`
- **Currencies:** `GET /currencies`, `GET /currencies/by-code/{code}`, `GET/PUT/DELETE /currencies/{refId}`, `POST /currencies`, `PATCH /{refId}/{set-base|activate|deactivate}`
- **Exchange Rates:** `GET /exchange-rates`, `GET /exchange-rates/effective`, `GET /exchange-rates/convert`, `POST /exchange-rates`, `POST /exchange-rates/bulk`, `GET/PUT/DELETE /{refId}`, `PATCH /{refId}/{activate|deactivate}`
- **Geography:** `/countries` (incl. `GET /countries/{countryRefId}/regions`) and `/regions`
- **Units of Measure:** `/units-of-measure` (incl. `GET /units-of-measure/convert`) and `/uom-conversions`
- **Tax Codes:** `/tax-codes` (incl. `POST /tax-codes/calculate`, `PATCH /{refId}/set-default`)
- **Payment Terms:** `/payment-terms` (incl. `POST /payment-terms/calculate-schedule`, `PATCH /{refId}/set-default`)
- **Payment Methods:** `/payment-methods` (incl. `PATCH /{refId}/set-default`)
- **Number Sequences:** `/number-sequences` (incl. `POST /preview`, `GET /{refId}/counters`, `PUT /{refId}/counters/seed`). Document number generation is internal-only (via `INumberSequenceGeneratorService` or Mediator commands) and not exposed over HTTP to users.
- **`/enum/*`** (returns `IReadOnlyList<UnifiedOptionItemDto>`): `exchange-rate-types`, `uom-dimensions`, `tax-types`, `payment-method-categories`, `region-types`, `rounding-modes`, `sequence-reset-policies`, `sequence-overflow-policies`, `sequence-template-tokens`
- **`/lookup/*`** (returns `PagedResponse<UnifiedOptionItemDto>`): `currencies`, `countries`, `regions`, `languages`, `time-zones`, `units-of-measure`, `tax-codes`, `payment-terms`, `payment-methods`, `number-sequences`, `document-types`

---

## 7. Roadmap

- **Phase 2:** Warehouses & Storage Locations, Fiscal Years & Accounting Periods, Holiday / Working Calendars, Reason Codes, Banks & Branches.
- **Phase 3:** Shared Business Partners (Customers / Vendors), Partner Addresses, Partner Contacts, Partner Bank Accounts.
- **Phase 1b (Frontend):** React admin/dashboard configuration screens consuming `/enum/*`, `/lookup/*`, and the live `/number-sequences/preview` tester.

## Production Hardening & Concurrency Guarantees

- **Retry-safe, contention-free PostgreSQL sequence allocation:** `NumberSequenceGeneratorService` runs its atomic `INSERT ... ON CONFLICT ("TenantId", "RuleId", "ScopeBucketKey", "PeriodBucketKey") DO UPDATE ... RETURNING "LastValue"` inside `dbContext.Database.CreateExecutionStrategy().ExecuteAsync(...)` on a dedicated pooled `NpgsqlConnection` + transaction (never borrowing or closing EF Core's owned connection), and updates `"LastFormattedNumber"` in the same transaction before commit — eliminating `NpgsqlOperationInProgressException`, EF Core concurrent-context errors, and lost-update races.
- **Deterministic multi-tenant counter index:** `NumberSequenceCounterConfiguration` explicitly calls `builder.IsMultiTenant()` and defines the unique index on `("TenantId", "RuleId", "ScopeBucketKey", "PeriodBucketKey")` so `ApplyTenantIsolationByDefault()` never reorders columns expected by `ON CONFLICT`.
- **Tenant-isolated, concurrency-safe seeding:** `MasterDataDefaultSeeder` uses surgical `.IgnoreQueryFilters([QueryFilters.SoftDelete])` (preserving Finbuckle tenant isolation across shared databases), per-tenant `SemaphoreSlim` serialization, and PostgreSQL `pg_advisory_xact_lock(hashtext(...))` inside the configured execution strategy to prevent `23505` unique collisions under parallel seeding requests.
- **Batched queries & SQL projections:** `BulkUpsertExchangeRates` batches currency and existing-rate lookups in a single round-trip with natural-key deduplication; ExchangeRate, Geography, UoM, and Lookup queries project directly in SQL (`.Select(...)`) without `.Include(...)`; all Search and Lookup endpoints support whitelisted multi-column `Sort` (`-code,name`, `code desc`, safe default fallback).
- **Extended calculations & referential integrity:** `CurrencyExchangeService` supports direct, inverse, and tenant-base-currency triangulation (`EUR -> THB -> JPY`) on active currencies; `UomConversionService` performs cycle-safe BFS up to 4 hops (`TON -> KG -> G -> MG`) on active units; `Region` enforces same-country parent and ancestor cycle checks; `Currency` / `UnitOfMeasure` deletes block when referenced by active rates/conversions and record `DeletedBy` from `ICurrentUser`; all `POST` creation endpoints support opt-in `Idempotency-Key` via `.WithIdempotency()`.


---

## Global ISO Entities & Next-Phase Notes

### Global Entities (`IGlobalEntity` — No `TenantId` Isolation)
The following entities follow international ISO standards and are shared once globally across all tenants:
- **`Currency`** (ISO 4217) — seeded via `DataStandardizer.Money` (`Iso4217CurrencyCurrent`) enriched with Thai names, symbols, and cash rounding from `IsoCurrencyCatalog`. Unique key: `Code`.
- **`Country`** (ISO 3166-1) — seeded via `DataStandardizer.Geography` (`Iso3166Part1Alpha2Country`) enriched with Thai names, phone dial codes, default currency, and postal regex from `IsoCountryCatalog`. Unique keys: `Alpha2Code`, `Alpha3Code`.
- **`Region`** (ISO 3166-2) — all world subdivisions (~3,000+ / 5,000+ ISO 3166-2 entries across all countries) seeded via `DataStandardizer.Geography` (`Iso3166Part2Subdivision`) with parent-child hierarchy wired automatically and Thai names/postal prefixes overlaid from `IsoThaiRegionCatalog`. Unique key: `Code`.
- **`Language`** (ISO 639-1) — seeded via `DataStandardizer.Language` (`Iso639Part1Language`) enriched with `CultureInfo` native names, RTL flags, and Thai display names. Unique key: `Code`.
- **`IsoTimeZone`** (IANA TZDB, table `TimeZones`) — canonical IANA time zones (~400+ active zones + `UTC`) seeded via `TimeZoneConverter` + `TimeZoneNames` enriched with Windows IDs, ISO 3166-1 `CountryCode`, Thai/English CLDR names, standard/daylight abbreviations, UTC offsets, and DST flags. Unique key: `Code`. Endpoints: `GET /api/v1/master-data/time-zones`, `GET /api/v1/master-data/time-zones/{*code}`, `GET /api/v1/master-data/lookup/time-zones`.

### Next-Phase Note: Functional / Base Currency
> [!IMPORTANT]
> `IsBaseCurrency` has been removed from global `Currency` because functional/base currency varies per company/legal entity.
> In the next phase, add **`BaseCurrencyCode`** to **`LegalEntity`** (in the `Organization` module) and re-enable base-currency triangulation inside `CurrencyExchangeService.ConvertAsync` using the caller's legal entity base currency.

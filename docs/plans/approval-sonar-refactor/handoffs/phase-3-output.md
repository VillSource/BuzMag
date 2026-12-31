# Phase 3 Handoff Output — Domain Aggregate & Internal Helpers

> **Status**: Complete  
> **Target Errors Fixed**: 13 / 13 (`S104`, `S138`, `S1541`, `S3776`)  
> **Remaining Errors in `src/VillsourceModules/Approval`**: **30** (`Approval.Contracts`: **0**, `Approval.Workflows`: **0**, `Approval`: **30**)

---

## 1. Files Modified / Added

### Added Files
1. `src/VillsourceModules/Approval/Villsource.BuzMag.Approval/Domain/Documents/ApprovalDocument.Lifecycle.cs`
   - New `public sealed partial class ApprovalDocument` file containing terminal lifecycle transitions and audit/notice helpers moved verbatim from `ApprovalDocument.cs`:
     - `public void Complete(...)`
     - `public void Withdraw(...)`
     - `public void Cancel(...)`
     - `public void MarkFaulted(string? reason, DateTimeOffset nowUtc)`
     - `public ApprovalLog AppendLog(...)`
     - `public void RequestNotice(string recipientUserId, string title, string message)`
     - `private ApprovalLog AppendLogInternal(...)`
     - `private void CancelOpenStagesAndReviews(DateTimeOffset nowUtc)`
     - `private void EnsureNotTerminal(string operation)`
2. `src/VillsourceModules/Approval/Villsource.BuzMag.Approval/Services/Internal/ApprovalActionMetadataHelper.Validation.cs`
   - New `internal static partial class ApprovalActionMetadataHelper` file containing submission and field validation helpers:
     - `public static void ValidateSubmissionAgainstMetadata(ApprovalActionDefinitionDto actionDef, string? comment, string? actionInputJson)` (signature unchanged)
     - `private static void ValidateRequiredComment(ApprovalActionDefinitionDto actionDef, string? comment)`
     - `private static bool TryGetConfiguredFields(JsonElement metadata, out JsonElement fieldsElement)`
     - `private static JsonDocument? ParseActionInputObject(string? actionInputJson, string actionName)`
     - `private static void ValidateConfiguredFields(string actionName, JsonElement fieldsElement, JsonElement? inputRoot)`
     - `private static void ValidateSingleField(string actionName, JsonElement field, JsonElement? inputRoot, List<string> errors)`
     - `private static bool TryResolveFieldValue(JsonElement? inputRoot, string fieldName, out JsonElement value)`
     - `private static bool IsFieldRequired(JsonElement field)`
     - `private static bool IsEmptyJsonValue(JsonElement value)`
     - `private static void ValidateFieldType(string fieldName, string fieldType, JsonElement value, List<string> errors)`
     - `private static bool IsNumericFieldType(string fieldType)`
     - `private static bool IsBooleanFieldType(string fieldType)`
     - `private static bool IsValidNumberValue(JsonElement value)`
     - `private static bool IsValidBooleanValue(JsonElement value)`
     - `private static bool TryGetPropertyCaseInsensitive(JsonElement obj, string name, out JsonElement value)`

### Modified Files
1. `src/VillsourceModules/Approval/Villsource.BuzMag.Approval/Domain/Documents/ApprovalDocument.cs`
   - Retains all state properties, backing fields (`_stages`, `_reviews`, `_logs`), private EF constructor, `IsTerminal`, `Submit(...)`, `OpenStage(...)`, `AssignReviewer(...)`, `AddComment(...)`, and `SetBusinessStatus(...)` (~321 lines, well under `S104` 500-LOC limit).
   - Zero EF Core model, backing field, or domain event payload changes.
2. `src/VillsourceModules/Approval/Villsource.BuzMag.Approval/Services/Internal/ApprovalPayloadHelper.cs`
   - Refactored `TryExtractByPath` by extracting:
     - `private static string NormalizePath(string path)`
     - `private static bool TryStepToken(JsonElement current, PathToken token, out JsonElement next)`
   - Refactored `ConvertValue` by extracting:
     - `private static bool IsNullOrUndefined(JsonElement element)`
     - `private static (bool Found, object? Value) ConvertString(JsonElement element)`
     - `private static (bool Found, object? Value) ConvertJson(JsonElement element)`
   - Refactored `TokenizePath` by extracting:
     - `private static bool TryReadArrayIndexToken(string path, int openBracketIndex, out PathToken token, out int nextIndex)`
     - `private static int ReadPropertySegment(string path, int startIndex, List<PathToken> tokens)`
   - Preserved all JSON path tokenization edge cases (`$.`, `$`, array indexing, unclosed/non-numeric brackets returning empty tokens, case-insensitive property lookup).
3. `src/VillsourceModules/Approval/Villsource.BuzMag.Approval/Services/Internal/ApprovalActionMetadataHelper.cs`
   - Converted class declaration to `internal static partial class ApprovalActionMetadataHelper`.
   - Refactored `ParseStoredActions` by extracting:
     - `private static StoredApprovalAction? TryParseStoredActionElement(JsonElement item)`
     - `private static bool TryReadNonEmptyStringProperty(JsonElement obj, string propertyName, out string value)` (reused by `ApprovalActionMetadataHelper.Validation.cs`)
     - `private static bool TryReadBooleanProperty(JsonElement obj, string propertyName, out bool value)`
   - Refactored `CreateDefaultMetadata` by extracting `private static JsonObject BuildMetadataObject(string label, string variant, string? icon, int order, bool requiresComment)` and switching on `action.ToUpperInvariant()` (omitting `"icon"` for custom actions to preserve exact JSON output).
   - Moved `ValidateSubmissionAgainstMetadata`, `IsEmptyJsonValue`, `ValidateFieldType`, and `TryGetPropertyCaseInsensitive` to `ApprovalActionMetadataHelper.Validation.cs`.

---

## 2. Backward Compatibility Confirmation

All public and internal method signatures consumed by `ApprovalService`, `ApprovalRuntimeBridge`, `ApproverResolverService`, and `ApprovalDecisionService` remain 100% unchanged:
- `ApprovalDocument` (all properties, constructors, and methods unchanged)
- `ApprovalPayloadHelper`: `CloneDocument`, `ToElsaCompatibleObject`, `TryExtractByPath`
- `ApprovalActionMetadataHelper`: `BuildAllowedActionsJson`, `MergeActionTrigger`, `ParseAllowedActions`, `TryFindStoredAction`, `TryGetActionBookmarkId`, `BuildStringArrayJson`, `ParseStringSet`, `ValidateSubmissionAgainstMetadata`

---

## 3. Verification Results

Command:
```powershell
$out = dotnet build src/VillsourceModules/Approval/Villsource.BuzMag.Approval/Villsource.BuzMag.Approval.csproj --no-restore 2>&1
$phase3Hits = $out | Select-String "ApprovalDocument\.cs|ApprovalDocument\.Lifecycle|ApprovalPayloadHelper|ApprovalActionMetadataHelper"
$nonSonar = $out | Select-String ": (error|warning) (?!S\d+:)" | Select-Object -Unique
$sonar = $out | Select-String ": error S\d+:" | Select-Object -Unique
```

Result:
- Phase 3 target files (`ApprovalDocument*`, `ApprovalPayloadHelper`, `ApprovalActionMetadataHelper*`): **0 errors / 0 warnings**
- Non-Sonar errors/warnings: **0**
- Unique Sonar errors in `Villsource.BuzMag.Approval`: **30** (down from 43 — exact Phase 3 target)

---

## 4. Notes for Phase 4
- No rule suppressions, `.editorconfig`, or `SonarLint.xml` changes were made.
- No files in `Services/ApprovalService.cs`, `Services/ApprovalRuntimeBridge.cs`, `Services/ApproverResolverService.cs`, `Services/ApprovalDecisionService.cs`, or `src/BuildingBlocks` were touched.
- Remaining 30 Sonar errors are strictly in Phase 4 (`ApprovalService`, `ApprovalRuntimeBridge`, `ApproverResolverService` — 18 errors) and Phase 5 (`ApprovalDecisionService` — 12 errors).
- No `git commit` was created; changes are ready for coordinator verification and commit.

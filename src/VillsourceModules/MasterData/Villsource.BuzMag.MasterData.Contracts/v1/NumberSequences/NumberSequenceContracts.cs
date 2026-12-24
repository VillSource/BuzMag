using FSH.Framework.Shared.Persistence;
using Mediator;
using Villsource.BuzMag.MasterData.Contracts.Dtos.NumberSequences;

namespace Villsource.BuzMag.MasterData.Contracts.v1.NumberSequences;

public sealed record CreateNumberSequenceRuleCommand(
    string Code,
    string Name,
    string InternationalName,
    string DocumentTypeCode,
    string FormatTemplate,
    string ResetPolicy,
    string? LegalEntityRefId = null,
    string? LegalEntityCode = null,
    string? ScopeCode = null,
    string? Prefix = null,
    string? Suffix = null,
    int FiscalYearStartMonth = 1,
    bool UseFiscalCalendarForSubPeriods = false,
    int ResetDayOfWeek = 1,
    string TimeZoneId = "Asia/Bangkok",
    long StartNumber = 1,
    int IncrementBy = 1,
    int PaddingLength = 4,
    string PaddingChar = "0",
    long? MaxNumber = null,
    string OverflowPolicy = "EXPAND",
    bool SeparateCounterPerScope = true,
    bool AllowBackdatedGeneration = true,
    bool IsDefaultForDocumentType = false,
    DateTimeOffset? ValidFrom = null,
    DateTimeOffset? ValidTo = null,
    bool IsActive = true) : ICommand<string>;

public sealed record UpdateNumberSequenceRuleCommand(
    string Code,
    string Name,
    string InternationalName,
    string FormatTemplate,
    string ResetPolicy,
    string? LegalEntityRefId = null,
    string? LegalEntityCode = null,
    string? ScopeCode = null,
    string? Prefix = null,
    string? Suffix = null,
    int FiscalYearStartMonth = 1,
    bool UseFiscalCalendarForSubPeriods = false,
    int ResetDayOfWeek = 1,
    string TimeZoneId = "Asia/Bangkok",
    long StartNumber = 1,
    int IncrementBy = 1,
    int PaddingLength = 4,
    string PaddingChar = "0",
    long? MaxNumber = null,
    string OverflowPolicy = "EXPAND",
    bool SeparateCounterPerScope = true,
    bool AllowBackdatedGeneration = true,
    bool IsDefaultForDocumentType = false,
    DateTimeOffset? ValidFrom = null,
    DateTimeOffset? ValidTo = null) : ICommand<string>;

public sealed record ActivateNumberSequenceRuleCommand(string Code) : ICommand<string>;
public sealed record DeactivateNumberSequenceRuleCommand(string Code) : ICommand<string>;
public sealed record DeleteNumberSequenceRuleCommand(string Code) : ICommand<string>;

public sealed record SeedNumberSequenceCounterCommand(
    string RuleCode,
    string ScopeBucketKey,
    string PeriodBucketKey,
    long LastValue) : ICommand<NumberSequenceCounterDto>;

public sealed record GenerateDocumentNumberCommand(
    string DocumentTypeCode,
    DateTimeOffset? ReferenceTimestamp = null,
    string? LegalEntityRefId = null,
    string? LegalEntityCode = null,
    string? ScopeCode = null,
    string? SequenceRuleCode = null) : ICommand<GeneratedDocumentNumberDto>;

public sealed record GenerateDocumentNumberBatchCommand(
    string DocumentTypeCode,
    int Count,
    DateTimeOffset? ReferenceTimestamp = null,
    string? LegalEntityRefId = null,
    string? LegalEntityCode = null,
    string? ScopeCode = null,
    string? SequenceRuleCode = null) : ICommand<IReadOnlyList<GeneratedDocumentNumberDto>>;

public sealed record PreviewNumberSequenceQuery(
    string DocumentTypeCode,
    string? FormatTemplate = null,
    string? ResetPolicy = null,
    int? FiscalYearStartMonth = null,
    bool? UseFiscalCalendarForSubPeriods = null,
    int? ResetDayOfWeek = null,
    string? TimeZoneId = null,
    string? Prefix = null,
    string? Suffix = null,
    long? StartNumber = null,
    int? PaddingLength = null,
    string? PaddingChar = null,
    DateTimeOffset? ReferenceTimestamp = null,
    string? LegalEntityRefId = null,
    string? LegalEntityCode = null,
    string? ScopeCode = null,
    string? SequenceRuleCode = null,
    long? SampleSequenceNumber = null) : IQuery<NumberSequencePreviewDto>;

public sealed record GetNumberSequenceRuleByCodeQuery(string Code) : IQuery<NumberSequenceRuleDto>;

public sealed record GetNumberSequenceCountersQuery(string RuleCode) : IQuery<IReadOnlyList<NumberSequenceCounterDto>>;

public sealed record SearchNumberSequenceRulesQuery(
    int PageNumber = 1,
    int PageSize = 20,
    string? DocumentTypeCode = null,
    string? LegalEntityRefId = null,
    string? ScopeCode = null,
    string? ResetPolicy = null,
    string? Keyword = null,
    bool? IsActive = null,
    string? Sort = null) : IQuery<PagedResponse<NumberSequenceRuleDto>>;

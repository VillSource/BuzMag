namespace Villsource.BuzMag.MasterData.Contracts.Dtos.NumberSequences;

public sealed record NumberSequenceRuleDto(
    string Code,
    string Name,
    string InternationalName,
    string DocumentTypeCode,
    string? LegalEntityRefId,
    string? LegalEntityCode,
    string? ScopeCode,
    string? Prefix,
    string? Suffix,
    string FormatTemplate,
    string ResetPolicy,
    int FiscalYearStartMonth,
    bool UseFiscalCalendarForSubPeriods,
    int ResetDayOfWeek,
    string TimeZoneId,
    long StartNumber,
    int IncrementBy,
    int PaddingLength,
    string PaddingChar,
    long? MaxNumber,
    string OverflowPolicy,
    bool SeparateCounterPerScope,
    bool AllowBackdatedGeneration,
    bool IsDefaultForDocumentType,
    DateTimeOffset? ValidFrom,
    DateTimeOffset? ValidTo,
    bool IsSystemSeeded,
    bool IsActive);

public sealed record NumberSequenceCounterDto(
    string RefId,
    string RuleCode,
    string ScopeBucketKey,
    string PeriodBucketKey,
    long LastValue,
    long AllocatedCount,
    string? LastFormattedNumber,
    DateTimeOffset LastGeneratedOnUtc);

public sealed record GeneratedDocumentNumberDto(
    string FormattedNumber,
    long SequenceNumber,
    string SequenceRuleCode,
    string DocumentTypeCode,
    string PeriodBucketKey,
    string ScopeBucketKey,
    DateOnly LocalReferenceDate);

public sealed record NumberSequencePreviewDto(
    string SequenceRuleCode,
    string DocumentTypeCode,
    string FormatTemplate,
    string ResetPolicy,
    string TimeZoneId,
    string ScopeBucketKey,
    string PeriodBucketKey,
    DateOnly LocalReferenceDate,
    long SampleSequenceNumber,
    string FormattedSample);

public sealed record SeedMasterDataResultDto(
    int CurrenciesAdded,
    int CountriesAdded,
    int RegionsAdded,
    int LanguagesAdded,
    int TimeZonesAdded,
    int UnitsOfMeasureAdded,
    int UomConversionsAdded,
    int TaxCodesAdded,
    int PaymentTermsAdded,
    int PaymentMethodsAdded,
    int NumberSequencesAdded);

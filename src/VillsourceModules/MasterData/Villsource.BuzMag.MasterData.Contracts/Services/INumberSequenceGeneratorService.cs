using Villsource.BuzMag.MasterData.Contracts.Dtos.NumberSequences;

namespace Villsource.BuzMag.MasterData.Contracts.Services;

public sealed record NumberGenerationRequest(
    string DocumentTypeCode,
    DateTimeOffset? ReferenceTimestamp = null,
    string? LegalEntityRefId = null,
    string? LegalEntityCode = null,
    string? ScopeCode = null,
    string? SequenceRuleCode = null);

public sealed record NumberBatchGenerationRequest(
    string DocumentTypeCode,
    int Count,
    DateTimeOffset? ReferenceTimestamp = null,
    string? LegalEntityRefId = null,
    string? LegalEntityCode = null,
    string? ScopeCode = null,
    string? SequenceRuleCode = null);

public sealed record NumberSequencePreviewRequest(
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
    long? SampleSequenceNumber = null);

public interface INumberSequenceGeneratorService
{
    ValueTask<GeneratedDocumentNumberDto> GenerateNextAsync(
        NumberGenerationRequest request,
        CancellationToken cancellationToken = default);

    ValueTask<IReadOnlyList<GeneratedDocumentNumberDto>> GenerateBatchAsync(
        NumberBatchGenerationRequest request,
        CancellationToken cancellationToken = default);

    ValueTask<NumberSequencePreviewDto> PreviewAsync(
        NumberSequencePreviewRequest request,
        CancellationToken cancellationToken = default);
}

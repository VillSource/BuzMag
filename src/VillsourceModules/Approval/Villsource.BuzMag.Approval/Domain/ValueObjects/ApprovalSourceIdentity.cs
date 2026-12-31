using System.Diagnostics.CodeAnalysis;

namespace Villsource.BuzMag.Approval.Domain.ValueObjects;

public sealed record ApprovalSourceIdentity
{
    private ApprovalSourceIdentity(
        string source,
        string documentType,
        string documentNo,
        string? sourceDocumentRefId,
        string? sourceUrl)
    {
        Source = source;
        DocumentType = documentType;
        DocumentNo = documentNo;
        SourceDocumentRefId = sourceDocumentRefId;
        SourceUrl = sourceUrl;
    }

    public string Source { get; }
    public string DocumentType { get; }
    public string DocumentNo { get; }
    public string? SourceDocumentRefId { get; }
    public string? SourceUrl { get; }

    public static ApprovalSourceIdentity Create(
        string source,
        string documentType,
        string documentNo,
        string? sourceDocumentRefId = null,
        string? sourceUrl = null) =>
        new(
            DomainText.Required(source, ApprovalRules.MaxSourceLength),
            DomainText.Required(documentType, ApprovalRules.MaxDocTypeLength),
            DomainText.Required(documentNo, ApprovalRules.MaxDocNoLength),
            DomainText.Optional(sourceDocumentRefId, ApprovalRules.MaxRefIdLength),
            DomainText.Optional(sourceUrl, ApprovalRules.MaxUrlLength));

    [SuppressMessage("Globalization", "CA1308:Normalize strings to uppercase", Justification = "Correlation ID convention uses lowercase source and documentType segments.")]
    public string BuildCorrelationId(int attemptNo)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(attemptNo);
        return $"{Source.ToLowerInvariant()}:{DocumentType.ToLowerInvariant()}:{DocumentNo}:{attemptNo}";
    }
}

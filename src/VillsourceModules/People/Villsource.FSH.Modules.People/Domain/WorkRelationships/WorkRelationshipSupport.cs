using System.Text.RegularExpressions;
using FSH.Framework.Core.Domain;
using Villsource.FSH.Modules.People.Contracts.Constants;
using Villsource.FSH.Modules.People.Domain.Persons;
using Villsource.Tool.UniqueKey;

namespace Villsource.FSH.Modules.People.Domain.WorkRelationships;

public static partial class WorkRelationshipRules
{
    public const int MinWorkerCodeLength = 2;
    public const int MaxWorkerCodeLength = 40;
    public const int MaxReasonLength = 500;

    [GeneratedRegex(@"^[A-Z0-9][A-Z0-9\-_]{1,39}$", RegexOptions.CultureInvariant)]
    private static partial Regex WorkerCodeRegex();

    public static string NormalizeAndValidateWorkerCode(string workerCode)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(workerCode);
        var normalized = workerCode.Trim().ToUpperInvariant();
        if (!WorkerCodeRegex().IsMatch(normalized))
        {
            throw new ArgumentException(
                $"WorkerCode '{workerCode}' must be {MinWorkerCodeLength}-{MaxWorkerCodeLength} uppercase alphanumeric characters, hyphens, or underscores.",
                nameof(workerCode));
        }

        return normalized;
    }

    public static bool IsValidWorkerCode(string? workerCode) =>
        !string.IsNullOrWhiteSpace(workerCode) &&
        WorkerCodeRegex().IsMatch(workerCode.Trim().ToUpperInvariant());

    public static void ValidateLifecycleDates(
        DateTimeOffset hireDateUtc,
        DateTimeOffset? probationEndUtc,
        DateTimeOffset? expectedEndUtc,
        DateTimeOffset? terminationUtc)
    {
        if (probationEndUtc.HasValue && probationEndUtc.Value < hireDateUtc)
        {
            throw new ArgumentException("ProbationEndDate cannot be earlier than HireDate.", nameof(probationEndUtc));
        }

        if (expectedEndUtc.HasValue && expectedEndUtc.Value < hireDateUtc)
        {
            throw new ArgumentException("ExpectedEndDate cannot be earlier than HireDate.", nameof(expectedEndUtc));
        }

        if (terminationUtc.HasValue && terminationUtc.Value < hireDateUtc)
        {
            throw new ArgumentException("TerminationDate cannot be earlier than HireDate.", nameof(terminationUtc));
        }
    }
}

public sealed record WorkerHiredDomainEvent(
    Guid WorkRelationshipId,
    string WorkRelationshipRefId,
    Guid PersonId,
    string PersonRefId,
    string LegalEntityRefId,
    string WorkerCode,
    string WorkerType,
    string EngagementCategory,
    string Status,
    DateTimeOffset EffectiveDateUtc,
    Guid EventId,
    DateTimeOffset OccurredOnUtc) : DomainEvent(EventId, OccurredOnUtc);

public sealed record WorkerStatusChangedDomainEvent(
    Guid WorkRelationshipId,
    string WorkRelationshipRefId,
    Guid PersonId,
    string PersonRefId,
    string LegalEntityRefId,
    string WorkerCode,
    string PreviousStatus,
    string NewStatus,
    DateTimeOffset EffectiveDateUtc,
    Guid EventId,
    DateTimeOffset OccurredOnUtc) : DomainEvent(EventId, OccurredOnUtc);

public sealed record WorkerTerminatedDomainEvent(
    Guid WorkRelationshipId,
    string WorkRelationshipRefId,
    Guid PersonId,
    string PersonRefId,
    string? UserId,
    string LegalEntityRefId,
    string WorkerCode,
    DateTimeOffset TerminationDateUtc,
    string TerminationCategory,
    string? Reason,
    Guid EventId,
    DateTimeOffset OccurredOnUtc) : DomainEvent(EventId, OccurredOnUtc);

public sealed partial class WorkRelationshipPeriod : BaseEntity<Guid>, IAuditableEntity, ISoftDeletable
{
    private WorkRelationshipPeriod() { }

    public string ReferenceId { get; } = VillsourceId.Key;
    public Guid WorkRelationshipId { get; private set; }
    public string Status { get; private set; } = default!;
    public string EngagementCategory { get; private set; } = default!;
    public DateTimeOffset EffectiveFrom { get; private set; }
    public DateTimeOffset? EffectiveTo { get; private set; }
    public string? ReasonCode { get; private set; }
    public Guid? SourceTransactionId { get; private set; }

    internal static WorkRelationshipPeriod Create(
        Guid workRelationshipId,
        string status,
        string engagementCategory,
        DateTimeOffset effectiveFromUtc,
        DateTimeOffset? effectiveToUtc = null,
        string? reasonCode = null,
        Guid? sourceTransactionId = null)
    {
        var resolvedStatus = WorkRelationshipStatus.FromKey(status);
        var resolvedCategory = Contracts.Constants.EngagementCategory.FromKey(engagementCategory);
        var from = effectiveFromUtc.ToUniversalTime();
        var to = effectiveToUtc?.ToUniversalTime();

        if (to.HasValue && to.Value <= from)
        {
            throw new ArgumentException("EffectiveTo must be strictly after EffectiveFrom for status periods.", nameof(effectiveToUtc));
        }

        return new WorkRelationshipPeriod
        {
            Id = Guid.CreateVersion7(),
            WorkRelationshipId = workRelationshipId,
            Status = resolvedStatus.Key,
            EngagementCategory = resolvedCategory.Key,
            EffectiveFrom = from,
            EffectiveTo = to,
            ReasonCode = PersonRules.NormalizeOptionalText(reasonCode, WorkRelationshipRules.MaxReasonLength, nameof(reasonCode)),
            SourceTransactionId = sourceTransactionId
        };
    }

    internal void CloseAt(DateTimeOffset effectiveToUtc)
    {
        var utc = effectiveToUtc.ToUniversalTime();
        EffectiveTo = utc <= EffectiveFrom ? EffectiveFrom : utc;
    }

    internal void AttachTransaction(Guid transactionId) => SourceTransactionId = transactionId;

    internal void CancelScheduled()
    {
        if (IsDeleted) return;
        IsDeleted = true;
        DeletedOnUtc = DateTimeOffset.UtcNow;
    }

    public bool IsEffectiveAt(DateTimeOffset asOfUtc)
    {
        var utc = asOfUtc.ToUniversalTime();
        return !IsDeleted &&
               (!EffectiveTo.HasValue || EffectiveTo.Value > EffectiveFrom) &&
               EffectiveFrom <= utc &&
               (!EffectiveTo.HasValue || EffectiveTo.Value > utc);
    }
}

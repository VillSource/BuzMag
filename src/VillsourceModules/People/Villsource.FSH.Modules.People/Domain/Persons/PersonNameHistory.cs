using FSH.Framework.Core.Domain;
using Villsource.Tool.UniqueKey;

namespace Villsource.FSH.Modules.People.Domain.Persons;

public sealed partial class PersonNameHistory : BaseEntity<Guid>, IAuditableEntity, ISoftDeletable
{
    private PersonNameHistory() { }

    public string ReferenceId { get; } = VillsourceId.Key;
    public Guid PersonId { get; private set; }
    public string Title { get; private set; } = default!;
    public string FirstName { get; private set; } = default!;
    public string? MiddleName { get; private set; }
    public string LastName { get; private set; } = default!;
    public string InternationalTitle { get; private set; } = default!;
    public string InternationalFirstName { get; private set; } = default!;
    public string? InternationalMiddleName { get; private set; }
    public string InternationalLastName { get; private set; } = default!;
    public DateTimeOffset EffectiveFrom { get; private set; }
    public DateTimeOffset? EffectiveTo { get; private set; }
    public string? ChangeReason { get; private set; }
    public Guid? SourceTransactionId { get; private set; }

    public string FullName => PersonRules.FormatFullName(Title, FirstName, MiddleName, LastName);
    public string InternationalFullName => PersonRules.FormatFullName(InternationalTitle, InternationalFirstName, InternationalMiddleName, InternationalLastName);

    internal static PersonNameHistory Create(
        Guid personId,
        string title,
        string firstName,
        string? middleName,
        string lastName,
        string internationalTitle,
        string internationalFirstName,
        string? internationalMiddleName,
        string internationalLastName,
        DateTimeOffset effectiveFromUtc,
        DateTimeOffset? effectiveToUtc = null,
        string? changeReason = null,
        Guid? sourceTransactionId = null)
    {
        var from = effectiveFromUtc.ToUniversalTime();
        var to = effectiveToUtc?.ToUniversalTime();
        if (to.HasValue && to.Value <= from)
        {
            throw new ArgumentException("EffectiveTo must be strictly after EffectiveFrom for name history slices.", nameof(effectiveToUtc));
        }

        return new PersonNameHistory
        {
            Id = Guid.CreateVersion7(),
            PersonId = personId,
            Title = title,
            FirstName = firstName,
            MiddleName = middleName,
            LastName = lastName,
            InternationalTitle = internationalTitle,
            InternationalFirstName = internationalFirstName,
            InternationalMiddleName = internationalMiddleName,
            InternationalLastName = internationalLastName,
            EffectiveFrom = from,
            EffectiveTo = to,
            ChangeReason = PersonRules.NormalizeOptionalText(changeReason, PersonRules.MaxReasonLength, nameof(changeReason)),
            SourceTransactionId = sourceTransactionId
        };
    }

    internal void CloseAt(DateTimeOffset effectiveToUtc)
    {
        var utc = effectiveToUtc.ToUniversalTime();
        if (utc <= EffectiveFrom)
        {
            throw new InvalidOperationException("Cannot close a name history slice at or before its EffectiveFrom timestamp.");
        }

        EffectiveTo = utc;
    }

    internal void AttachTransaction(Guid transactionId) => SourceTransactionId = transactionId;

    internal void Delete(string? deletedBy, DateTimeOffset deletedOnUtc)
    {
        if (IsDeleted) return;
        IsDeleted = true;
        DeletedBy = deletedBy;
        DeletedOnUtc = deletedOnUtc;
    }

    public bool IsEffectiveAt(DateTimeOffset asOfUtc)
    {
        var utc = asOfUtc.ToUniversalTime();
        return !IsDeleted && EffectiveFrom <= utc && (!EffectiveTo.HasValue || EffectiveTo.Value > utc);
    }
}

using FSH.Framework.Core.Domain;
using Villsource.Tool.UniqueKey;

namespace Villsource.FSH.Modules.People.Domain.Persons;

public sealed partial class EmergencyContact : BaseEntity<Guid>, IAuditableEntity, ISoftDeletable
{
    private EmergencyContact() { }

    public string ReferenceId { get; } = VillsourceId.Key;
    public Guid PersonId { get; private set; }
    public string ContactName { get; private set; } = default!;
    public string Relationship { get; private set; } = default!;
    public string PrimaryPhone { get; private set; } = default!;
    public string? SecondaryPhone { get; private set; }
    public int PriorityOrder { get; private set; } = 1;

    internal static EmergencyContact Create(
        Guid personId,
        string contactName,
        string relationship,
        string primaryPhone,
        string? secondaryPhone,
        int priorityOrder)
    {
        if (priorityOrder < 1)
        {
            throw new ArgumentOutOfRangeException(nameof(priorityOrder), "PriorityOrder must be at least 1.");
        }

        return new EmergencyContact
        {
            Id = Guid.CreateVersion7(),
            PersonId = personId,
            ContactName = PersonRules.NormalizeRequiredText(contactName, nameof(contactName), PersonRules.MaxNameLength),
            Relationship = PersonRules.NormalizeRequiredText(relationship, nameof(relationship), PersonRules.MaxRelationshipLength),
            PrimaryPhone = PersonRules.NormalizeRequiredText(primaryPhone, nameof(primaryPhone), PersonRules.MaxPhoneLength),
            SecondaryPhone = PersonRules.NormalizeOptionalText(secondaryPhone, PersonRules.MaxPhoneLength, nameof(secondaryPhone)),
            PriorityOrder = priorityOrder
        };
    }

    internal void Update(
        string contactName,
        string relationship,
        string primaryPhone,
        string? secondaryPhone,
        int priorityOrder)
    {
        if (priorityOrder < 1)
        {
            throw new ArgumentOutOfRangeException(nameof(priorityOrder), "PriorityOrder must be at least 1.");
        }

        ContactName = PersonRules.NormalizeRequiredText(contactName, nameof(contactName), PersonRules.MaxNameLength);
        Relationship = PersonRules.NormalizeRequiredText(relationship, nameof(relationship), PersonRules.MaxRelationshipLength);
        PrimaryPhone = PersonRules.NormalizeRequiredText(primaryPhone, nameof(primaryPhone), PersonRules.MaxPhoneLength);
        SecondaryPhone = PersonRules.NormalizeOptionalText(secondaryPhone, PersonRules.MaxPhoneLength, nameof(secondaryPhone));
        PriorityOrder = priorityOrder;
    }

    internal void Delete(string? deletedBy, DateTimeOffset deletedOnUtc)
    {
        if (IsDeleted) return;
        IsDeleted = true;
        DeletedBy = deletedBy;
        DeletedOnUtc = deletedOnUtc;
    }
}

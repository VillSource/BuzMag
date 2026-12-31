namespace Villsource.BuzMag.Approval.Domain.ValueObjects;

public sealed record ApprovalActor
{
    private ApprovalActor(string? userId, string? personRefId, string? name)
    {
        UserId = userId;
        PersonRefId = personRefId;
        Name = name;
    }

    public static ApprovalActor System { get; } = new(null, null, null);

    public string? UserId { get; }
    public string? PersonRefId { get; }
    public string? Name { get; }

    public bool HasUser => UserId is not null;

    public static ApprovalActor RequiredUser(
        string userId,
        string? personRefId = null,
        string? name = null) =>
        new(
            DomainText.Required(userId, ApprovalRules.MaxActorIdLength),
            DomainText.Optional(personRefId, ApprovalRules.MaxRefIdLength),
            DomainText.Optional(name, ApprovalRules.MaxActorNameLength));

    public static ApprovalActor RequiredNamedUser(
        string userId,
        string name,
        string? personRefId = null) =>
        new(
            DomainText.Required(userId, ApprovalRules.MaxActorIdLength),
            DomainText.Optional(personRefId, ApprovalRules.MaxRefIdLength),
            DomainText.Required(name, ApprovalRules.MaxActorNameLength));

    public static ApprovalActor Optional(
        string? userId,
        string? personRefId = null,
        string? name = null)
    {
        string? normalizedUserId = DomainText.Optional(userId, ApprovalRules.MaxActorIdLength);
        string? normalizedPersonRefId = DomainText.Optional(personRefId, ApprovalRules.MaxRefIdLength);
        string? normalizedName = DomainText.Optional(name, ApprovalRules.MaxActorNameLength);

        return normalizedUserId is null && normalizedPersonRefId is null && normalizedName is null
            ? System
            : new ApprovalActor(normalizedUserId, normalizedPersonRefId, normalizedName);
    }

    public bool IsOnBehalfOf(ApprovalAnchor anchor)
    {
        ArgumentNullException.ThrowIfNull(anchor);

        if (PersonRefId is not null)
        {
            return !string.Equals(PersonRefId, anchor.PersonRefId, StringComparison.OrdinalIgnoreCase);
        }

        return anchor.UserId is not null
            && UserId is not null
            && !string.Equals(UserId, anchor.UserId, StringComparison.OrdinalIgnoreCase);
    }
}

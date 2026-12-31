namespace Villsource.BuzMag.Approval.Domain.ValueObjects;

public sealed record ApprovalAnchor
{
    private ApprovalAnchor(string personRefId, string? userId, string? name)
    {
        PersonRefId = personRefId;
        UserId = userId;
        Name = name;
    }

    public string PersonRefId { get; }
    public string? UserId { get; }
    public string? Name { get; }

    public static ApprovalAnchor Create(
        string personRefId,
        string? userId = null,
        string? name = null) =>
        new(
            DomainText.Required(personRefId, ApprovalRules.MaxRefIdLength),
            DomainText.Optional(userId, ApprovalRules.MaxActorIdLength),
            DomainText.Optional(name, ApprovalRules.MaxActorNameLength));
}

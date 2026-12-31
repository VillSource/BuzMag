namespace Villsource.BuzMag.Approval.Domain.ValueObjects;

public sealed record ReviewerAssignment
{
    private ReviewerAssignment(
        ApprovalActor reviewer,
        string resolvedByRule,
        string? delegatedFromPersonRefId,
        string? delegatedFromName)
    {
        Reviewer = reviewer;
        ResolvedByRule = resolvedByRule;
        DelegatedFromPersonRefId = delegatedFromPersonRefId;
        DelegatedFromName = delegatedFromName;
    }

    public ApprovalActor Reviewer { get; }
    public string ResolvedByRule { get; }
    public string? DelegatedFromPersonRefId { get; }
    public string? DelegatedFromName { get; }

    public static ReviewerAssignment Create(
        string userId,
        string displayName,
        string resolvedByRule,
        string? personRefId = null,
        string? delegatedFromPersonRefId = null,
        string? delegatedFromName = null) =>
        new(
            ApprovalActor.RequiredNamedUser(userId, displayName, personRefId),
            DomainText.Required(resolvedByRule, ApprovalRules.MaxResolvedByRuleLength),
            DomainText.Optional(delegatedFromPersonRefId, ApprovalRules.MaxRefIdLength),
            DomainText.Optional(delegatedFromName, ApprovalRules.MaxActorNameLength));
}

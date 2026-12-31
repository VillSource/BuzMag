using StronglyTypedIds;

[assembly: StronglyTypedIdDefaults(Template.Guid, "guid-efcore", "guid-v7")]

namespace Villsource.BuzMag.Approval.Domain.Identifiers;

[StronglyTypedId]
public readonly partial struct ApprovalDocumentId;

[StronglyTypedId]
public readonly partial struct ApprovalStageId;

[StronglyTypedId]
public readonly partial struct ApprovalReviewId;

[StronglyTypedId]
public readonly partial struct ApprovalLogId;

[StronglyTypedId(Template.String, "string-efcore", "villsource-refid")]
public readonly partial struct ApprovalDocumentRefId;

[StronglyTypedId(Template.String, "string-efcore", "villsource-refid")]
public readonly partial struct ApprovalStageRefId;

[StronglyTypedId(Template.String, "string-efcore", "villsource-refid")]
public readonly partial struct ApprovalReviewRefId;

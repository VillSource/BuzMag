using System.Diagnostics.CodeAnalysis;

namespace Villsource.BuzMag.Approval.Contracts.Constants;

public enum ApprovalDocumentStatus
{
    Submitted,
    InReview,
    Approved,
    Rejected,
    Returned,
    Withdrawn,
    Cancelled,
    Faulted
}

[SuppressMessage("Naming", "CA1720:Identifier contains type name", Justification = "Contract enum member name matches API and workflow schema.")]
public enum ApprovalStageMode
{
    Single,
    FirstResponder,
    ParallelAll,
    ParallelQuorum,
    ParallelPercent,
    ParallelCollectAll
}

public enum ApprovalStageStatus
{
    Pending,
    Completed,
    Cancelled,
    Expired
}

public enum ApprovalReviewStatus
{
    Pending,
    Reviewed,
    Superseded,
    Reassigned,
    Expired,
    Cancelled
}

public enum ApprovalLogEventType
{
    Submitted,
    StageOpened,
    ReviewerAssigned,
    Commented,
    ActionTaken,
    StatusChanged,
    Escalated,
    Withdrawn,
    Cancelled,
    Completed,
    AutoDecision,
    Faulted
}

public enum ApprovalSubmissionScope
{
    Self,
    OnBehalfOfOthers,
    All
}

public enum DirectApproverKind
{
    User,
    Person,
    Position
}

public enum ApprovalSubjectKind
{
    Anchor,
    Initiator
}

public enum ManagerApproverKind
{
    EffectiveManager,
    DirectManager,
    DottedLineManager
}

public enum OrgUnitApproverScope
{
    SubjectOrgUnit,
    AncestorOrgUnit,
    SpecificOrgUnit
}

public enum ReportingChainMode
{
    AnyInReportingLine,
    MinJobGrade
}

public enum NoticeRecipientKind
{
    Anchor,
    Initiator,
    Both,
    SpecificTargets
}

[SuppressMessage("Naming", "CA1720:Identifier contains type name", Justification = "Contract enum member names represent JSON payload value types.")]
public enum PayloadValueType
{
    String,
    Decimal,
    Int,
    Bool,
    Date,
    Json
}

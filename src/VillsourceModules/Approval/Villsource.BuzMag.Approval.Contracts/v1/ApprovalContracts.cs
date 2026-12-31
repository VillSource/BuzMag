using System.Text.Json;
using FSH.Framework.Shared.Persistence;
using Mediator;
using Villsource.BuzMag.Approval.Contracts.Constants;
using Villsource.BuzMag.Approval.Contracts.Dtos;

namespace Villsource.BuzMag.Approval.Contracts.v1;

public sealed record ListMySubmittedApprovalsQuery(
    ApprovalSubmissionScope Scope = ApprovalSubmissionScope.Self,
    string? Source = null,
    string? DocumentType = null,
    ApprovalDocumentStatus? Status = null,
    string? Keyword = null,
    int? PageNumber = 1,
    int? PageSize = 20,
    string? Sort = null) : IQuery<PagedResponse<ApprovalDocumentSummaryDto>>, IPagedQuery
{
    public int? PageNumber { get; set; } = PageNumber;
    public int? PageSize { get; set; } = PageSize;
    public string? Sort { get; set; } = Sort;
}

public sealed record ListApprovalsSubmittedForMeQuery(
    string? Source = null,
    string? DocumentType = null,
    ApprovalDocumentStatus? Status = null,
    string? Keyword = null,
    int? PageNumber = 1,
    int? PageSize = 20,
    string? Sort = null) : IQuery<PagedResponse<ApprovalDocumentSummaryDto>>, IPagedQuery
{
    public int? PageNumber { get; set; } = PageNumber;
    public int? PageSize { get; set; } = PageSize;
    public string? Sort { get; set; } = Sort;
}

public sealed record ListApprovalInboxQuery(
    string? Source = null,
    string? DocumentType = null,
    string? Keyword = null,
    bool? OverdueOnly = null,
    int? PageNumber = 1,
    int? PageSize = 20,
    string? Sort = null) : IQuery<PagedResponse<ApprovalInboxItemDto>>, IPagedQuery
{
    public int? PageNumber { get; set; } = PageNumber;
    public int? PageSize { get; set; } = PageSize;
    public string? Sort { get; set; } = Sort;
}

public sealed record GetApprovalInboxCountQuery : IQuery<ApprovalInboxCountDto>;

public sealed record ListApprovalInboxHistoryQuery(
    string? Source = null,
    string? DocumentType = null,
    ApprovalDocumentStatus? Status = null,
    ApprovalReviewStatus? ReviewStatus = null,
    string? Keyword = null,
    bool? OverdueOnly = null,
    int? PageNumber = 1,
    int? PageSize = 20,
    string? Sort = null) : IQuery<PagedResponse<ApprovalInboxHistoryItemDto>>, IPagedQuery
{
    public int? PageNumber { get; set; } = PageNumber;
    public int? PageSize { get; set; } = PageSize;
    public string? Sort { get; set; } = Sort;
}

public sealed record GetApprovalDocumentDetailQuery(string DocumentRefId) : IQuery<ApprovalDocumentDetailDto>;

public sealed record GetApprovalBySourceQuery(
    string Source,
    string DocumentType,
    string DocumentNo) : IQuery<ApprovalDocumentDetailDto>;

public sealed record GetApprovalLogsQuery(string DocumentRefId) : IQuery<IReadOnlyList<ApprovalLogItemDto>>;

public sealed record GetAvailableApprovalActionsQuery(string DocumentRefId) : IQuery<AvailableApprovalActionsDto>;

public sealed record SubmitApprovalActionRequest(
    string Action,
    string? Comment = null,
    JsonElement? ActionInput = null,
    string? ReviewRefId = null);

public sealed record SubmitApprovalActionCommand(
    string DocumentRefId,
    string Action,
    string? Comment = null,
    string? ActionInputJson = null,
    string? ReviewRefId = null) : ICommand<SubmitApprovalActionResponse>;

public sealed record SubmitApprovalActionResponse(
    bool Applied,
    string DocumentRefId,
    string ReviewRefId,
    string ActionTaken,
    bool IsCustomAction,
    bool StageCompleted,
    ApprovalDocumentStatus DocumentStatus,
    string? BusinessStatus,
    bool IsProcessCompleted,
    DateTimeOffset ActionedAtUtc);

public sealed record AddApprovalCommentRequest(string Comment);

public sealed record AddApprovalCommentCommand(
    string DocumentRefId,
    string Comment) : ICommand<ApprovalLogItemDto>;

public sealed record WithdrawApprovalDocumentRequest(string? Reason = null);

public sealed record WithdrawApprovalDocumentCommand(
    string DocumentRefId,
    string? Reason = null) : ICommand<bool>;

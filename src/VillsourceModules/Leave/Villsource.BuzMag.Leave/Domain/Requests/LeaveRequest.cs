using FSH.Framework.Core.Domain;
using Villsource.BuzMag.Leave.Contracts.Constants;
using Villsource.Tool.UniqueKey;

namespace Villsource.BuzMag.Leave.Domain.Requests;

public sealed partial class LeaveRequest : BaseEntity<Guid>, IAuditableEntity, ISoftDeletable
{
    private readonly List<LeaveRequestDay> _days = [];

    private LeaveRequest() { }

    public string ReferenceId { get; } = VillsourceId.Key;
    public string RequestNo { get; private set; } = default!;
    public string EmployeeRefId { get; private set; } = default!;
    public Guid LeaveTypeId { get; private set; }
    public int PolicyYear { get; private set; }
    public DateOnly StartDate { get; private set; }
    public DateOnly EndDate { get; private set; }
    public LeaveDayPortion Portion { get; private set; } = LeaveDayPortion.FullDay;
    public decimal? RequestedHoursPerDay { get; private set; }
    public decimal TotalUnits { get; private set; }
    public LeaveUnitType UnitType { get; private set; } = LeaveUnitType.FullDay;
    public string? Reason { get; private set; }
#pragma warning disable CA1002 // Persisted as JSON via EF Core ValueConverter and ValueComparer<List<string>>.
    public List<string> AttachmentRefs { get; private set; } = [];
#pragma warning restore CA1002
    public LeaveRequestStatus Status { get; private set; } = LeaveRequestStatus.Draft;
    public DateTimeOffset? SubmittedAt { get; private set; }
    public string? CurrentWorkflowInstanceId { get; private set; }
    public string? ExternalWorkflowStatus { get; private set; }

    public IReadOnlyCollection<LeaveRequestDay> Days => _days.AsReadOnly();

    public static LeaveRequest CreateDraft(
        string requestNo,
        string employeeRefId,
        Guid leaveTypeId,
        DateOnly startDate,
        DateOnly endDate,
        LeaveDayPortion portion,
        decimal? requestedHoursPerDay,
        LeaveUnitType unitType,
        string? reason = null,
        IEnumerable<string>? attachmentRefs = null)
    {
        if (leaveTypeId == Guid.Empty)
        {
            throw new ArgumentException("LeaveTypeId is required.", nameof(leaveTypeId));
        }

        if (endDate < startDate)
        {
            throw new ArgumentException("EndDate cannot be earlier than StartDate.", nameof(endDate));
        }

        ArgumentNullException.ThrowIfNull(portion);
        ArgumentNullException.ThrowIfNull(unitType);

        if (portion == LeaveDayPortion.Hours && requestedHoursPerDay is null or <= 0m)
        {
            throw new ArgumentException("RequestedHoursPerDay must be greater than zero when Portion is HOURS.", nameof(requestedHoursPerDay));
        }

        return new LeaveRequest
        {
            Id = Guid.CreateVersion7(),
            RequestNo = LeaveRules.NormalizeRequiredText(requestNo, nameof(requestNo), LeaveRules.MaxRequestNoLength),
            EmployeeRefId = LeaveRules.NormalizeRequiredText(employeeRefId, nameof(employeeRefId), LeaveRules.MaxRefIdLength),
            LeaveTypeId = leaveTypeId,
            PolicyYear = startDate.Year,
            StartDate = startDate,
            EndDate = endDate,
            Portion = portion,
            RequestedHoursPerDay = requestedHoursPerDay,
            TotalUnits = 0m,
            UnitType = unitType,
            Reason = LeaveRules.NormalizeOptionalText(reason, LeaveRules.MaxReasonLength, nameof(reason)),
            AttachmentRefs = NormalizeAttachments(attachmentRefs),
            Status = LeaveRequestStatus.Draft
        };
    }

    public void UpdateDraft(
        Guid leaveTypeId,
        DateOnly startDate,
        DateOnly endDate,
        LeaveDayPortion portion,
        decimal? requestedHoursPerDay,
        LeaveUnitType unitType,
        string? reason,
        IEnumerable<string>? attachmentRefs)
    {
        if (Status != LeaveRequestStatus.Draft && Status != LeaveRequestStatus.Returned)
        {
            throw new InvalidOperationException($"Only DRAFT or RETURNED leave requests can be updated. Current status: {Status.Key}.");
        }

        if (leaveTypeId == Guid.Empty)
        {
            throw new ArgumentException("LeaveTypeId is required.", nameof(leaveTypeId));
        }

        if (endDate < startDate)
        {
            throw new ArgumentException("EndDate cannot be earlier than StartDate.", nameof(endDate));
        }

        ArgumentNullException.ThrowIfNull(portion);
        ArgumentNullException.ThrowIfNull(unitType);

        if (portion == LeaveDayPortion.Hours && requestedHoursPerDay is null or <= 0m)
        {
            throw new ArgumentException("RequestedHoursPerDay must be greater than zero when Portion is HOURS.", nameof(requestedHoursPerDay));
        }

        LeaveTypeId = leaveTypeId;
        PolicyYear = startDate.Year;
        StartDate = startDate;
        EndDate = endDate;
        Portion = portion;
        RequestedHoursPerDay = requestedHoursPerDay;
        UnitType = unitType;
        Reason = LeaveRules.NormalizeOptionalText(reason, LeaveRules.MaxReasonLength, nameof(reason));
        AttachmentRefs = NormalizeAttachments(attachmentRefs);
    }

    public void ReplaceDays(IEnumerable<LeaveRequestDay> days, decimal totalUnits)
    {
        ArgumentNullException.ThrowIfNull(days);

        var list = days.ToList();
        _days.Clear();
        _days.AddRange(list);
        TotalUnits = totalUnits;
    }

    public void ClearCalculatedSnapshot()
    {
        _days.Clear();
        TotalUnits = 0m;
    }

    internal void AddDay(LeaveRequestDay day)
    {
        ArgumentNullException.ThrowIfNull(day);
        _days.Add(day);
    }

    internal void RemoveDay(LeaveRequestDay day)
    {
        ArgumentNullException.ThrowIfNull(day);
        _days.Remove(day);
    }

    internal void SetTotalUnits(decimal totalUnits)
    {
        TotalUnits = totalUnits;
    }

    public void MarkSubmitted(DateTimeOffset submittedAt, string workflowInstanceId)
    {
        Status = LeaveRequestStatus.Submitted;
        SubmittedAt = submittedAt;
        CurrentWorkflowInstanceId = LeaveRules.NormalizeRequiredText(workflowInstanceId, nameof(workflowInstanceId), LeaveRules.MaxWorkflowInstanceIdLength);
        ExternalWorkflowStatus = "SUBMITTED";
    }

    public void RestoreToPriorState(LeaveRequestStatus status, DateTimeOffset? submittedAt, string? workflowInstanceId)
    {
        ArgumentNullException.ThrowIfNull(status);

        Status = status;
        SubmittedAt = submittedAt;
        CurrentWorkflowInstanceId = workflowInstanceId;
    }

    public void MarkApproved(string? externalStatus = null)
    {
        Status = LeaveRequestStatus.Approved;
        ExternalWorkflowStatus = LeaveRules.NormalizeOptionalText(externalStatus ?? "APPROVED", LeaveRules.MaxExternalWorkflowStatusLength, nameof(externalStatus));
    }

    public void MarkRejected(string? externalStatus = null)
    {
        Status = LeaveRequestStatus.Rejected;
        ExternalWorkflowStatus = LeaveRules.NormalizeOptionalText(externalStatus ?? "REJECTED", LeaveRules.MaxExternalWorkflowStatusLength, nameof(externalStatus));
    }

    public void MarkReturned(string? externalStatus = null)
    {
        Status = LeaveRequestStatus.Returned;
        CurrentWorkflowInstanceId = null;
        ExternalWorkflowStatus = LeaveRules.NormalizeOptionalText(externalStatus ?? "RETURNED", LeaveRules.MaxExternalWorkflowStatusLength, nameof(externalStatus));
    }

    public void MarkCancelled(string? externalStatus = null)
    {
        Status = LeaveRequestStatus.Cancelled;
        ExternalWorkflowStatus = LeaveRules.NormalizeOptionalText(externalStatus ?? "CANCELLED", LeaveRules.MaxExternalWorkflowStatusLength, nameof(externalStatus));
    }

    public void Delete(string? deletedBy)
    {
        if (IsDeleted)
        {
            return;
        }

        IsDeleted = true;
        DeletedBy = deletedBy;
        DeletedOnUtc = DateTimeOffset.UtcNow;
    }

    private static List<string> NormalizeAttachments(IEnumerable<string>? attachmentRefs) =>
        attachmentRefs is null
            ? []
            : attachmentRefs
                .Where(static r => !string.IsNullOrWhiteSpace(r))
                .Select(static r => r.Trim())
                .Distinct(StringComparer.OrdinalIgnoreCase)
                .ToList();
}

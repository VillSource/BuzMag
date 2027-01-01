using System.Net;
using FSH.Framework.Core.Domain;
using FSH.Framework.Core.Exceptions;
using Villsource.BuzMag.Leave.Contracts.Constants;
using Villsource.BuzMag.Leave.Domain.Identifiers;
using Villsource.BuzMag.Leave.Domain.LeaveTypes;
using Villsource.BuzMag.Leave.Domain.Specs;
using Villsource.BuzMag.Leave.Domain.ValueObjects;

namespace Villsource.BuzMag.Leave.Domain.Requests;

public enum WorkflowCallbackDisposition
{
    Apply,
    AlreadyInTargetState,
    StaleOrInvalidCallback
}

public enum CancellationDisposition
{
    AlreadyCancelled,
    CannotCancelRejected,
    CancelDraftOrReturned,
    ReleaseSubmittedReservation,
    RefundApprovedUsage
}

public sealed record LeaveRequestPriorState(
    LeaveRequestStatus Status,
    DateTimeOffset? SubmittedAt,
    WorkflowInstanceKey? CurrentWorkflowInstanceId);

public sealed record LeaveDaysReconciliationResult(
    IReadOnlyList<LeaveRequestDay> AddedDays,
    IReadOnlyList<LeaveRequestDay> RemovedDays);

public sealed partial class LeaveRequest : AggregateRoot<LeaveRequestId>, IAuditableEntity, ISoftDeletable
{
    private readonly List<LeaveRequestDay> _days = [];

    private LeaveRequest() { }

    public LeaveRequestRefId ReferenceId { get; private set; }
    public LeaveRequestNo RequestNo { get; private set; }
    public EmployeeRefId EmployeeRefId { get; private set; }
    public LeaveTypeId LeaveTypeId { get; private set; }
    public PolicyYear PolicyYear { get; private set; }
    public DateOnly StartDate { get; private set; }
    public DateOnly EndDate { get; private set; }
    public LeaveDayPortion Portion { get; private set; } = LeaveDayPortion.FullDay;
    public RequestedHours? RequestedHoursPerDay { get; private set; }
    public LeaveUnits TotalUnits { get; private set; } = LeaveUnits.Zero;
    public LeaveUnitType UnitType { get; private set; } = LeaveUnitType.FullDay;
    public string? Reason { get; private set; }
#pragma warning disable CA1002 // Persisted as JSON via EF Core ValueConverter and ValueComparer<List<string>>.
    public List<string> AttachmentRefs { get; private set; } = [];
#pragma warning restore CA1002
    public LeaveRequestStatus Status { get; private set; } = LeaveRequestStatus.Draft;
    public DateTimeOffset? SubmittedAt { get; private set; }
    public WorkflowInstanceKey? CurrentWorkflowInstanceId { get; private set; }
    public string? ExternalWorkflowStatus { get; private set; }

    public IReadOnlyCollection<LeaveRequestDay> Days => _days.AsReadOnly();

    public string DocumentKey => RequestNo.Value;

    public static LeaveRequest CreateDraft(LeaveRequestDraftSpec spec)
    {
        ArgumentNullException.ThrowIfNull(spec);
        ArgumentNullException.ThrowIfNull(spec.Duration);

        return new LeaveRequest
        {
            Id = LeaveRequestId.NewV7(),
            ReferenceId = LeaveRequestRefId.Next(),
            RequestNo = spec.RequestNo,
            EmployeeRefId = spec.EmployeeRefId,
            LeaveTypeId = spec.LeaveTypeId,
            PolicyYear = spec.DateRange.PolicyYear,
            StartDate = spec.DateRange.StartDate,
            EndDate = spec.DateRange.EndDate,
            Portion = spec.Duration.Portion,
            RequestedHoursPerDay = spec.Duration.RequestedHoursPerDay,
            TotalUnits = LeaveUnits.Zero,
            UnitType = spec.Duration.UnitType,
            Reason = DomainText.Optional(spec.Reason, LeaveRules.MaxReasonLength),
            AttachmentRefs = NormalizeAttachments(spec.AttachmentRefs),
            Status = LeaveRequestStatus.Draft
        };
    }

    public void EnsureEditable()
    {
        if (Status != LeaveRequestStatus.Draft && Status != LeaveRequestStatus.Returned)
        {
            throw new CustomException(
                $"Only DRAFT or RETURNED leave requests can be updated. Current status: {Status.Key}.",
                [],
                HttpStatusCode.Conflict);
        }
    }

    public void EnsureSubmittable(LeaveType leaveType)
    {
        ArgumentNullException.ThrowIfNull(leaveType);

        if (Status != LeaveRequestStatus.Draft && Status != LeaveRequestStatus.Returned)
        {
            throw new CustomException(
                $"Only DRAFT or RETURNED leave requests can be submitted. Current status: {Status.Key}.",
                [],
                HttpStatusCode.Conflict);
        }

        if (!leaveType.IsActive)
        {
            throw new CustomException(
                $"Leave type '{leaveType.Code.Value}' is inactive.",
                [],
                HttpStatusCode.UnprocessableEntity);
        }

        if (leaveType.Capabilities.IsMissingRequiredAttachment(AttachmentRefs.Count))
        {
            throw new CustomException(
                $"Leave type '{leaveType.Code.Value}' requires at least one attachment.",
                [],
                HttpStatusCode.UnprocessableEntity);
        }
    }

    public void UpdateDraft(
        LeaveTypeId leaveTypeId,
        LeaveDateRange dateRange,
        LeaveDurationSpec duration,
        string? reason,
        IEnumerable<string>? attachmentRefs)
    {
        EnsureEditable();
        ArgumentNullException.ThrowIfNull(duration);

        LeaveTypeId = leaveTypeId;
        PolicyYear = dateRange.PolicyYear;
        StartDate = dateRange.StartDate;
        EndDate = dateRange.EndDate;
        Portion = duration.Portion;
        RequestedHoursPerDay = duration.RequestedHoursPerDay;
        UnitType = duration.UnitType;
        Reason = DomainText.Optional(reason, LeaveRules.MaxReasonLength);
        AttachmentRefs = NormalizeAttachments(attachmentRefs);
    }

    public LeaveDaysReconciliationResult ApplyCalculatedSchedule(
        IReadOnlyList<CalculatedLeaveDaySpec> calculatedDays,
        LeaveUnits totalUnits)
    {
        ArgumentNullException.ThrowIfNull(calculatedDays);

        var existingByDate = _days.ToDictionary(d => d.LeaveDate);
        var incomingDates = calculatedDays.Select(d => d.LeaveDate).ToHashSet();
        var removed = _days.Where(d => !incomingDates.Contains(d.LeaveDate)).ToList();

        foreach (var day in removed)
        {
            _days.Remove(day);
        }

        var added = new List<LeaveRequestDay>();
        foreach (var spec in calculatedDays)
        {
            if (existingByDate.TryGetValue(spec.LeaveDate, out var existing))
            {
                existing.Update(
                    spec.Portion,
                    spec.DeductedUnits,
                    spec.ResolvedDayType,
                    spec.ShiftDefinitionRefId,
                    spec.WasCounted);
            }
            else
            {
                var created = LeaveRequestDay.Create(
                    Id,
                    spec.LeaveDate,
                    spec.Portion,
                    spec.DeductedUnits,
                    spec.ResolvedDayType,
                    spec.ShiftDefinitionRefId,
                    spec.WasCounted);

                _days.Add(created);
                added.Add(created);
            }
        }

        TotalUnits = totalUnits;
        return new LeaveDaysReconciliationResult(added, removed);
    }

    public void ClearCalculatedSnapshot()
    {
        _days.Clear();
        TotalUnits = LeaveUnits.Zero;
    }

    public LeaveRequestPriorState CapturePriorState() =>
        new(Status, SubmittedAt, CurrentWorkflowInstanceId);

    public void RestoreToPriorState(LeaveRequestPriorState priorState)
    {
        ArgumentNullException.ThrowIfNull(priorState);

        Status = priorState.Status;
        SubmittedAt = priorState.SubmittedAt;
        CurrentWorkflowInstanceId = priorState.CurrentWorkflowInstanceId;
    }

    public WorkflowCallbackDisposition EvaluateWorkflowCallback(
        WorkflowInstanceKey callbackInstanceId,
        LeaveRequestStatus targetStatus)
    {
        ArgumentNullException.ThrowIfNull(targetStatus);

        bool sameInstance = CurrentWorkflowInstanceId.HasValue
                            && CurrentWorkflowInstanceId.Value == callbackInstanceId;

        if (targetStatus == LeaveRequestStatus.Returned)
        {
            if (Status == LeaveRequestStatus.Returned && !CurrentWorkflowInstanceId.HasValue)
            {
                return WorkflowCallbackDisposition.AlreadyInTargetState;
            }
        }
        else if (Status == targetStatus && sameInstance)
        {
            return WorkflowCallbackDisposition.AlreadyInTargetState;
        }

        return Status == LeaveRequestStatus.Submitted && sameInstance
            ? WorkflowCallbackDisposition.Apply
            : WorkflowCallbackDisposition.StaleOrInvalidCallback;
    }

    public CancellationDisposition EvaluateCancellation()
    {
        if (Status == LeaveRequestStatus.Cancelled)
        {
            return CancellationDisposition.AlreadyCancelled;
        }

        if (Status == LeaveRequestStatus.Rejected)
        {
            return CancellationDisposition.CannotCancelRejected;
        }

        if (Status == LeaveRequestStatus.Submitted)
        {
            return CancellationDisposition.ReleaseSubmittedReservation;
        }

        return Status == LeaveRequestStatus.Approved
            ? CancellationDisposition.RefundApprovedUsage
            : CancellationDisposition.CancelDraftOrReturned;
    }

    public void MarkSubmitted(DateTimeOffset submittedAt, WorkflowInstanceKey workflowInstanceId)
    {
        Status = LeaveRequestStatus.Submitted;
        SubmittedAt = submittedAt;
        CurrentWorkflowInstanceId = workflowInstanceId;
        ExternalWorkflowStatus = "SUBMITTED";
    }

    public void MarkApproved(string? externalStatus = null)
    {
        Status = LeaveRequestStatus.Approved;
        ExternalWorkflowStatus = DomainText.Optional(externalStatus ?? "APPROVED", LeaveRules.MaxExternalWorkflowStatusLength);
    }

    public void MarkRejected(string? externalStatus = null)
    {
        Status = LeaveRequestStatus.Rejected;
        ExternalWorkflowStatus = DomainText.Optional(externalStatus ?? "REJECTED", LeaveRules.MaxExternalWorkflowStatusLength);
    }

    public void MarkReturned(string? externalStatus = null)
    {
        Status = LeaveRequestStatus.Returned;
        CurrentWorkflowInstanceId = null;
        ExternalWorkflowStatus = DomainText.Optional(externalStatus ?? "RETURNED", LeaveRules.MaxExternalWorkflowStatusLength);
    }

    public void MarkCancelled(string? externalStatus = null)
    {
        Status = LeaveRequestStatus.Cancelled;
        ExternalWorkflowStatus = DomainText.Optional(externalStatus ?? "CANCELLED", LeaveRules.MaxExternalWorkflowStatusLength);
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

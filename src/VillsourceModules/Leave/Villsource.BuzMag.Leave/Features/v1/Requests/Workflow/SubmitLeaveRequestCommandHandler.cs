using System.Net;
using System.Text.Json;
using FluentValidation;
using FSH.Framework.Core.Context;
using FSH.Framework.Core.Domain;
using FSH.Framework.Core.Exceptions;
using Villsource.BuzMag.Workflows.Contracts.Constants;
using Mediator;
using Microsoft.EntityFrameworkCore;
using Villsource.BuzMag.Workflows.Contracts.Services;
using Villsource.BuzMag.Leave.Contracts.Constants;
using Villsource.BuzMag.Leave.Contracts.v1.Requests;
using Villsource.BuzMag.Leave.Data;
using Villsource.BuzMag.Leave.Domain;
using Villsource.BuzMag.Leave.Domain.LeaveBalances;
using Villsource.BuzMag.Leave.Domain.Requests;
using Villsource.BuzMag.Leave.Domain.Workflows;
using Villsource.BuzMag.Leave.Services;
using Villsource.BuzMag.People.Contracts.Services;

namespace Villsource.BuzMag.Leave.Features.v1.Requests.Workflow;

public sealed class SubmitLeaveRequestCommandValidator : AbstractValidator<SubmitLeaveRequestCommand>
{
    public SubmitLeaveRequestCommandValidator()
    {
        RuleFor(x => x.LeaveRequestRefId).NotEmpty();
        RuleFor(x => x.ActorId).MaximumLength(LeaveRules.MaxActorIdLength);
    }
}

public sealed class SubmitLeaveRequestCommandHandler(
    LeaveDbContext dbContext,
    ILeaveCalculationService calculationService,
    ILeaveBalanceLockProvider balanceLockProvider,
    IWorkflowExecutionService workflowExecutionService,
    IPeopleDirectoryService peopleDirectoryService,
    ICurrentUser? currentUser = null)
    : ICommandHandler<SubmitLeaveRequestCommand, LeaveSubmissionResultDto>
{
    private static readonly JsonSerializerOptions PayloadSerializerOptions = new(JsonSerializerDefaults.Web);

    public async ValueTask<LeaveSubmissionResultDto> Handle(
        SubmitLeaveRequestCommand command,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(command);

        string requestRefId = command.LeaveRequestRefId.Trim();
        var lockKey = await dbContext.LeaveRequests
            .AsNoTracking()
            .Where(x => x.ReferenceId == requestRefId)
            .Select(x => new { x.Id, x.EmployeeRefId, x.LeaveTypeId, x.PolicyYear })
            .FirstOrDefaultAsync(cancellationToken)
            .ConfigureAwait(false)
            ?? throw new NotFoundException($"Leave request '{requestRefId}' was not found.");

        string tenantId = dbContext.TenantInfo?.Id ?? "default";

        using IDisposable balanceLock = await balanceLockProvider
            .AcquireAsync(tenantId, lockKey.EmployeeRefId, lockKey.LeaveTypeId, lockKey.PolicyYear, cancellationToken)
            .ConfigureAwait(false);

        var request = await dbContext.LeaveRequests
            .Include(x => x.Days)
            .FirstOrDefaultAsync(x => x.Id == lockKey.Id, cancellationToken)
            .ConfigureAwait(false)
            ?? throw new NotFoundException($"Leave request '{requestRefId}' was not found.");

        if (!string.Equals(request.EmployeeRefId, lockKey.EmployeeRefId, StringComparison.Ordinal)
            || request.LeaveTypeId != lockKey.LeaveTypeId
            || request.PolicyYear != lockKey.PolicyYear)
        {
            throw new CustomException(
                "Leave request was modified concurrently. Please retry.",
                [],
                HttpStatusCode.Conflict);
        }

        if (request.Status != LeaveRequestStatus.Draft && request.Status != LeaveRequestStatus.Returned)
        {
            throw new CustomException(
                $"Only DRAFT or RETURNED leave requests can be submitted. Current status: {request.Status.Key}.",
                [],
                HttpStatusCode.Conflict);
        }

        var leaveType = await dbContext.LeaveTypes
            .AsNoTracking()
            .FirstOrDefaultAsync(x => x.Id == request.LeaveTypeId, cancellationToken)
            .ConfigureAwait(false)
            ?? throw new NotFoundException($"Leave type '{request.LeaveTypeId}' was not found.");

        if (!leaveType.IsActive)
        {
            throw new CustomException(
                $"Leave type '{leaveType.Code}' is inactive.",
                [],
                HttpStatusCode.UnprocessableEntity);
        }

        if (leaveType.RequiresAttachment && request.AttachmentRefs.Count == 0)
        {
            throw new CustomException(
                $"Leave type '{leaveType.Code}' requires at least one attachment.",
                [],
                HttpStatusCode.UnprocessableEntity);
        }

        var employeeContext = await ResolveEmployeeContextAsync(request.EmployeeRefId, cancellationToken)
            .ConfigureAwait(false);

        // Fail fast: resolve active 4-tier workflow binding BEFORE touching LeaveBalance.
        var binding = await ResolveWorkflowBindingAsync(
            request.LeaveTypeId,
            employeeContext.BranchRefId,
            cancellationToken).ConfigureAwait(false)
            ?? throw new CustomException(
                "No active workflow binding is configured for leave submission.",
                [],
                HttpStatusCode.UnprocessableEntity);

        var calc = await calculationService.CalculateAsync(
            request.EmployeeRefId,
            request.LeaveTypeId,
            request.StartDate,
            request.EndDate,
            request.Portion,
            request.RequestedHoursPerDay,
            excludeLeaveRequestId: request.Id,
            cancellationToken: cancellationToken).ConfigureAwait(false);

        if (calc.HasOverlap)
        {
            string overlapMessage = string.Join(" ", calc.ValidationErrors);
            throw new CustomException(overlapMessage, [], HttpStatusCode.Conflict);
        }

        var nonBalanceErrors = calc.ValidationErrors
            .Where(e => !e.StartsWith(LeaveCalculationService.InsufficientBalancePrefix, StringComparison.Ordinal))
            .ToList();

        if (nonBalanceErrors.Count > 0)
        {
            throw new CustomException(string.Join(" ", nonBalanceErrors), [], HttpStatusCode.UnprocessableEntity);
        }

        var priorStatus = request.Status;
        var priorSubmittedAt = request.SubmittedAt;
        string? priorWorkflowInstanceId = request.CurrentWorkflowInstanceId;

        var balance = await dbContext.LeaveBalances
            .FirstOrDefaultAsync(
                x => x.EmployeeRefId == request.EmployeeRefId
                     && x.LeaveTypeId == request.LeaveTypeId
                     && x.PolicyYear == request.PolicyYear,
                cancellationToken)
            .ConfigureAwait(false);

        bool createdNewBalance = false;
        if (balance is null)
        {
            if (!leaveType.AllowNegativeBalance)
            {
                throw new CustomException(
                    "Insufficient leave balance. No leave balance record exists for this leave type and policy year.",
                    [],
                    HttpStatusCode.Conflict);
            }

            balance = LeaveBalance.Create(request.EmployeeRefId, request.LeaveTypeId, request.PolicyYear);
            await dbContext.LeaveBalances.AddAsync(balance, cancellationToken).ConfigureAwait(false);
            createdNewBalance = true;
        }

        decimal priorUsed = balance.Used;
        decimal priorPending = balance.Pending;
        long priorVersion = balance.Version;

        try
        {
            balance.Reserve(calc.TotalUnits, leaveType.AllowNegativeBalance);
        }
        catch (CustomException ex)
        {
            throw new CustomException(ex.Message, [], HttpStatusCode.Conflict);
        }
        catch (InvalidOperationException ex)
        {
            throw new CustomException(ex.Message, [], HttpStatusCode.Conflict);
        }

        var submittedAt = DateTimeOffset.UtcNow;
        var reserveEntry = LeaveLedgerEntry.Create(
            balance.Id,
            LeaveLedgerTransactionType.Reserve,
            calc.TotalUnits,
            referenceEntityId: request.Id,
            remark: $"Reserved for leave request {request.RequestNo}.",
            createdBy: command.ActorId,
            createdAt: submittedAt);

        await dbContext.LeaveLedgerEntries.AddAsync(reserveEntry, cancellationToken).ConfigureAwait(false);

        int attemptNumber = (await dbContext.LeaveWorkflowExecutions
            .Where(x => x.LeaveRequestId == request.Id)
            .MaxAsync(x => (int?)x.AttemptNumber, cancellationToken)
            .ConfigureAwait(false) ?? 0) + 1;

        string documentKey = !string.IsNullOrWhiteSpace(request.RequestNo)
            ? request.RequestNo.Trim()
            : request.ReferenceId;
#pragma warning disable CA1308 // Correlation ID prefix intentionally uses lowercase source:objectType format.
        string correlationId =
            $"{LeaveModuleConstants.ModuleName.ToLowerInvariant()}:{LeaveModuleConstants.LeaveRequestDocumentTypeCode.ToLowerInvariant()}:{documentKey}";
#pragma warning restore CA1308
        var payload = BuildWorkflowPayload(
            request,
            leaveType.ReferenceId,
            leaveType.Code,
            leaveType.Name,
            leaveType.IsPaid,
            tenantId,
            attemptNumber,
            correlationId,
            employeeContext,
            calc);

        string inputPayloadJson = JsonSerializer.Serialize(payload, PayloadSerializerOptions);
        var inputMap = BuildWorkflowInputMap(payload);
        if (Guid.TryParse(((IAuditableEntity)request).CreatedBy, out Guid owner))
            inputMap[WorkflowTaskContextKeys.OwnerUserId] = owner;

        var execution = LeaveWorkflowExecution.Create(
            request.Id,
            attemptNumber,
            binding.WorkflowDefinitionId,
            correlationId,
            inputPayloadJson,
            command.ActorId,
            submittedAt);

        StartWorkflowResult? dispatchResult = null;
        string? dispatchError = null;

        try
        {
            string? initiator = await ResolveInitiatorPersonRefIdAsync(
                command.ActorId,
                ((IAuditableEntity)request).CreatedBy,
                cancellationToken).ConfigureAwait(false);

            string anchor = !string.IsNullOrWhiteSpace(employeeContext.PersonRefId)
                ? employeeContext.PersonRefId
                : request.EmployeeRefId;

            dispatchResult = await workflowExecutionService.StartWorkflowAsync(
                new StartWorkflowRequest(
                    WorkflowId: binding.WorkflowDefinitionId,
                    CorrelationId: correlationId,
                    ObjectType: LeaveModuleConstants.LeaveRequestDocumentTypeCode,
                    SourceName: LeaveModuleConstants.ModuleName,
                    Author: new WorkflowAuthor(
                        Anchor: anchor,
                        Initiator: initiator),
                    Context: inputMap),
                cancellationToken).ConfigureAwait(false);

            if (!dispatchResult.Succeeded || string.IsNullOrWhiteSpace(dispatchResult.WorkflowInstanceId))
            {
                dispatchError = string.IsNullOrWhiteSpace(dispatchResult.ErrorMessage)
                    ? "Workflow dispatch returned an unsuccessful result without an instance ID."
                    : dispatchResult.ErrorMessage;
            }
        }
#pragma warning disable CA1031 // Compensating rollback must catch external workflow dispatch failures so pending balance is never orphaned.
        catch (Exception ex)
        {
            dispatchError = ex.Message;
        }
#pragma warning restore CA1031

        if (dispatchError is not null || dispatchResult is null || string.IsNullOrWhiteSpace(dispatchResult.WorkflowInstanceId))
        {
            await CompensateFailedDispatchAsync(
                balance,
                createdNewBalance,
                priorUsed,
                priorPending,
                priorVersion,
                reserveEntry,
                request,
                priorStatus,
                priorSubmittedAt,
                priorWorkflowInstanceId,
                execution,
                dispatchError ?? "Workflow dispatch failed.",
                cancellationToken).ConfigureAwait(false);

            throw new CustomException(
                $"Workflow dispatch failed: {dispatchError ?? "Unknown error."}",
                [],
                HttpStatusCode.BadGateway);
        }

        execution.MarkDispatched(dispatchResult.WorkflowInstanceId, dispatchResult.WorkflowVersion ?? 1);
        await dbContext.LeaveWorkflowExecutions.AddAsync(execution, cancellationToken).ConfigureAwait(false);

        ReplaceRequestDays(request, calc.Days, calc.TotalUnits);
        request.MarkSubmitted(submittedAt, dispatchResult.WorkflowInstanceId);

        try
        {
            await LeaveWorkflowOutcomeHelper.SaveWithConcurrencyTranslationAsync(dbContext, cancellationToken)
                .ConfigureAwait(false);
        }
        catch
        {
            try
            {
                await workflowExecutionService
                    .CancelWorkflowAsync(dispatchResult.WorkflowInstanceId, CancellationToken.None)
                    .ConfigureAwait(false);
            }
#pragma warning disable CA1031 // Best-effort cleanup of orphaned workflow instance on persistence failure must not mask the original error.
            catch
            {
                // Ignore secondary cancellation errors so the original persistence exception propagates.
            }
#pragma warning restore CA1031

            throw;
        }

        return new LeaveSubmissionResultDto(
            request.ReferenceId,
            request.RequestNo,
            attemptNumber,
            binding.WorkflowDefinitionId,
            dispatchResult.WorkflowVersion,
            dispatchResult.WorkflowInstanceId,
            correlationId,
            calc.TotalUnits,
            balance.Available);
    }

    private async Task<string?> ResolveInitiatorPersonRefIdAsync(
        string? actorId,
        string? createdBy,
        CancellationToken cancellationToken)
    {
        if (!string.IsNullOrWhiteSpace(actorId))
        {
            string trimmedActorId = actorId.Trim();

            var personByRef = await peopleDirectoryService
                .GetPersonByRefIdAsync(trimmedActorId, cancellationToken: cancellationToken)
                .ConfigureAwait(false);
            if (personByRef is not null)
            {
                return personByRef.PersonRefId;
            }

            var personByActorUser = await peopleDirectoryService
                .GetPersonByUserIdAsync(trimmedActorId, cancellationToken: cancellationToken)
                .ConfigureAwait(false);
            if (personByActorUser is not null)
            {
                return personByActorUser.PersonRefId;
            }
        }

        string? userId = null;
        if (currentUser is not null && currentUser.IsAuthenticated())
        {
            Guid currentUserId = currentUser.GetUserId();
            if (currentUserId != Guid.Empty)
            {
                userId = currentUserId.ToString();
            }
        }

        if (string.IsNullOrWhiteSpace(userId) && !string.IsNullOrWhiteSpace(createdBy))
        {
            userId = createdBy.Trim();
        }

        if (string.IsNullOrWhiteSpace(userId))
        {
            return null;
        }

        var person = await peopleDirectoryService
            .GetPersonByUserIdAsync(userId, cancellationToken: cancellationToken)
            .ConfigureAwait(false);

        return person?.PersonRefId;
    }

    private async Task<EmployeeWorkflowContext> ResolveEmployeeContextAsync(
        string employeeRefId,
        CancellationToken cancellationToken)
    {
        var worker = await peopleDirectoryService
            .GetWorkerScheduleContextByRefIdAsync(employeeRefId, cancellationToken: cancellationToken)
            .ConfigureAwait(false);

        if (worker is null)
        {
            return new EmployeeWorkflowContext(
                employeeRefId,
                null,
                "UNKNOWN",
                "Unknown Employee",
                null,
                null,
                null);
        }

        string? managerRefId = null;
        if (!string.IsNullOrWhiteSpace(worker.PersonRefId))
        {
            var manager = await peopleDirectoryService
                .ResolveEffectiveManagerAsync(
                    worker.PersonRefId,
                    worker.LegalEntityRefId,
                    cancellationToken: cancellationToken)
                .ConfigureAwait(false);

            managerRefId = manager?.PrimaryApproverWorker?.WorkRelationshipRefId
                           ?? manager?.PrimaryApproverWorker?.PersonRefId;
        }

        return new EmployeeWorkflowContext(
            employeeRefId,
            worker.PersonRefId,
            worker.WorkerCode,
            worker.FullName,
            worker.WorkLocationTaxBranchRefId,
            worker.OrgUnitRefId,
            managerRefId);
    }

    private async Task<LeaveWorkflowBinding?> ResolveWorkflowBindingAsync(
        Guid leaveTypeId,
        string? branchRefId,
        CancellationToken cancellationToken)
    {
        var activeBindings = await dbContext.LeaveWorkflowBindings
            .AsNoTracking()
            .Where(x => x.TriggerKey == LeaveRules.DefaultTriggerKey && x.IsActive)
            .ToListAsync(cancellationToken)
            .ConfigureAwait(false);

        return activeBindings
            .Select(binding => new
            {
                Binding = binding,
                Tier = GetSpecificityTier(binding, leaveTypeId, branchRefId)
            })
            .Where(x => x.Tier > 0)
            .OrderByDescending(x => x.Tier)
            .ThenByDescending(x => x.Binding.Priority)
            .ThenBy(x => x.Binding.Id)
            .Select(x => x.Binding)
            .FirstOrDefault();
    }

    private static int GetSpecificityTier(LeaveWorkflowBinding binding, Guid leaveTypeId, string? branchRefId)
    {
        bool hasBranch = !string.IsNullOrWhiteSpace(branchRefId);
        bool branchMatches = hasBranch && string.Equals(binding.BranchRefId, branchRefId, StringComparison.Ordinal);

        if (binding.LeaveTypeId == leaveTypeId && branchMatches)
        {
            return 4;
        }

        if (binding.LeaveTypeId == leaveTypeId && string.IsNullOrWhiteSpace(binding.BranchRefId))
        {
            return 3;
        }

        if (!binding.LeaveTypeId.HasValue && branchMatches)
        {
            return 2;
        }

        if (!binding.LeaveTypeId.HasValue && string.IsNullOrWhiteSpace(binding.BranchRefId))
        {
            return 1;
        }

        return 0;
    }

    private async Task CompensateFailedDispatchAsync(
        LeaveBalance balance,
        bool createdNewBalance,
        decimal priorUsed,
        decimal priorPending,
        long priorVersion,
        LeaveLedgerEntry reserveEntry,
        LeaveRequest request,
        LeaveRequestStatus priorStatus,
        DateTimeOffset? priorSubmittedAt,
        string? priorWorkflowInstanceId,
        LeaveWorkflowExecution execution,
        string errorMessage,
        CancellationToken cancellationToken)
    {
        if (createdNewBalance)
        {
            dbContext.LeaveBalances.Remove(balance);
        }
        else
        {
            balance.RestoreSnapshot(priorUsed, priorPending, priorVersion);
            dbContext.Entry(balance).State = EntityState.Unchanged;
        }

        dbContext.LeaveLedgerEntries.Remove(reserveEntry);
        request.RestoreToPriorState(priorStatus, priorSubmittedAt, priorWorkflowInstanceId);
        dbContext.Entry(request).State = EntityState.Unchanged;

        execution.MarkFailed(errorMessage);
        await dbContext.LeaveWorkflowExecutions.AddAsync(execution, cancellationToken).ConfigureAwait(false);
        await dbContext.SaveChangesAsync(cancellationToken).ConfigureAwait(false);
    }

    private void ReplaceRequestDays(
        LeaveRequest request,
        IReadOnlyList<LeaveCalculationDayDto> calculatedDays,
        decimal totalUnits)
    {
        var existingByDate = request.Days.ToDictionary(d => d.LeaveDate);
        var incomingDates = calculatedDays.Select(d => d.Date).ToHashSet();

        var toRemove = request.Days
            .Where(d => !incomingDates.Contains(d.LeaveDate))
            .ToList();

        foreach (var removed in toRemove)
        {
            request.RemoveDay(removed);
        }

        if (toRemove.Count > 0)
        {
            dbContext.LeaveRequestDays.RemoveRange(toRemove);
        }

        var toAdd = new List<LeaveRequestDay>();
        foreach (var d in calculatedDays)
        {
            var portion = LeaveDayPortion.FromKey(d.Portion);
            if (existingByDate.TryGetValue(d.Date, out var existing))
            {
                existing.Update(portion, d.DeductedUnits, d.ResolvedDayType, d.ShiftDefinitionRefId, d.WasCounted);
            }
            else
            {
                var created = LeaveRequestDay.Create(
                    request.Id,
                    d.Date,
                    portion,
                    d.DeductedUnits,
                    d.ResolvedDayType,
                    d.ShiftDefinitionRefId,
                    d.WasCounted);

                request.AddDay(created);
                toAdd.Add(created);
            }
        }

        request.SetTotalUnits(totalUnits);
        if (toAdd.Count > 0)
        {
            dbContext.LeaveRequestDays.AddRange(toAdd);
        }
    }

    private static LeaveWorkflowInputPayload BuildWorkflowPayload(
        LeaveRequest request,
        string leaveTypeRefId,
        string leaveTypeCode,
        string leaveTypeName,
        bool isPaid,
        string tenantId,
        int attemptNumber,
        string correlationId,
        EmployeeWorkflowContext employeeContext,
        LeaveCalculationResultDto calc)
    {
        var employeePayload = new LeaveWorkflowEmployeePayload(
            employeeContext.EmployeeRefId,
            employeeContext.EmployeeCode,
            employeeContext.FullName,
            employeeContext.BranchRefId,
            employeeContext.DepartmentRefId,
            employeeContext.ManagerRefId);

        var leavePayload = new LeaveWorkflowLeavePayload(
            leaveTypeRefId,
            leaveTypeCode,
            leaveTypeName,
            isPaid,
            request.StartDate,
            request.EndDate,
            calc.TotalUnits,
            calc.UnitType,
            request.Reason,
            request.AttachmentRefs.Count > 0,
            request.AttachmentRefs.Count);

        var daysPayload = calc.Days
            .Select(d => new LeaveWorkflowDayPayload(
                d.Date,
                d.Portion,
                d.DeductedUnits,
                d.ResolvedDayType,
                d.WasCounted))
            .ToList();

        return new LeaveWorkflowInputPayload(
            request.ReferenceId,
            request.RequestNo,
            tenantId,
            attemptNumber,
            correlationId,
            employeePayload,
            leavePayload,
            daysPayload);
    }

    private static Dictionary<string, object?> BuildWorkflowInputMap(LeaveWorkflowInputPayload payload) =>
        new(StringComparer.Ordinal)
        {
            [WorkflowTaskContextKeys.DocumentId] = payload.LeaveRequestRefId,
            [WorkflowTaskContextKeys.DocumentNumber] = payload.RequestNo,
            [WorkflowTaskContextKeys.Title] = payload.RequestNo,
            ["payload"] = payload,
            ["leaveRequestRefId"] = payload.LeaveRequestRefId,
            ["requestNo"] = payload.RequestNo,
            ["tenantId"] = payload.TenantId,
            ["attemptNumber"] = payload.AttemptNumber,
            ["correlationId"] = payload.CorrelationId,
            ["employee"] = payload.Employee,
            ["leave"] = payload.Leave,
            ["days"] = payload.Days
        };

    private sealed record EmployeeWorkflowContext(
        string EmployeeRefId,
        string? PersonRefId,
        string EmployeeCode,
        string FullName,
        string? BranchRefId,
        string? DepartmentRefId,
        string? ManagerRefId);
}

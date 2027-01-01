using FSH.Framework.Core.Context;
using Villsource.BuzMag.Leave.Domain.Identifiers;
using Villsource.BuzMag.People.Contracts.Services;

namespace Villsource.BuzMag.Leave.Services.Workflows;

public sealed record LeaveEmployeeWorkflowContext(
    EmployeeRefId EmployeeRefId,
    string? PersonRefId,
    string EmployeeCode,
    string FullName,
    BranchRefId? BranchRefId,
    string? DepartmentRefId,
    string? ManagerRefId)
{
    public string AnchorRefId => !string.IsNullOrWhiteSpace(PersonRefId) ? PersonRefId : EmployeeRefId.Value;
}

public interface ILeaveActorResolver
{
    Task<LeaveEmployeeWorkflowContext> ResolveEmployeeContextAsync(
        EmployeeRefId employeeRefId,
        CancellationToken cancellationToken = default);

    Task<string?> ResolveInitiatorPersonRefIdAsync(
        string? actorId,
        string? createdBy,
        CancellationToken cancellationToken = default);
}

public sealed class LeaveActorResolver(
    IPeopleDirectoryService peopleDirectoryService,
    ICurrentUser? currentUser = null) : ILeaveActorResolver
{
    public async Task<LeaveEmployeeWorkflowContext> ResolveEmployeeContextAsync(
        EmployeeRefId employeeRefId,
        CancellationToken cancellationToken = default)
    {
        var worker = await peopleDirectoryService
            .GetWorkerScheduleContextByRefIdAsync(employeeRefId.Value, cancellationToken: cancellationToken)
            .ConfigureAwait(false);

        if (worker is null)
        {
            return new LeaveEmployeeWorkflowContext(
                employeeRefId,
                null,
                "UNKNOWN",
                "Unknown Employee",
                null,
                null,
                null);
        }

        string? managerRefId = await ResolveManagerRefIdAsync(
            worker.PersonRefId,
            worker.LegalEntityRefId,
            cancellationToken).ConfigureAwait(false);

        BranchRefId? branchRefId = BranchRefId.TryFrom(worker.WorkLocationTaxBranchRefId ?? string.Empty, out var parsed)
            ? parsed
            : null;

        return new LeaveEmployeeWorkflowContext(
            employeeRefId,
            worker.PersonRefId,
            worker.WorkerCode,
            worker.FullName,
            branchRefId,
            worker.OrgUnitRefId,
            managerRefId);
    }

    public async Task<string?> ResolveInitiatorPersonRefIdAsync(
        string? actorId,
        string? createdBy,
        CancellationToken cancellationToken = default)
    {
        string? fromActor = await TryResolveByActorIdAsync(actorId, cancellationToken).ConfigureAwait(false);
        if (fromActor is not null)
        {
            return fromActor;
        }

        string? fallbackUserId = ResolveFallbackUserId(createdBy);
        if (fallbackUserId is null)
        {
            return null;
        }

        var person = await peopleDirectoryService
            .GetPersonByUserIdAsync(fallbackUserId, cancellationToken: cancellationToken)
            .ConfigureAwait(false);

        return person?.PersonRefId;
    }

    private async Task<string?> ResolveManagerRefIdAsync(
        string? personRefId,
        string? legalEntityRefId,
        CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(personRefId))
        {
            return null;
        }

        var manager = await peopleDirectoryService
            .ResolveEffectiveManagerAsync(personRefId, legalEntityRefId, cancellationToken: cancellationToken)
            .ConfigureAwait(false);

        return manager?.PrimaryApproverWorker?.WorkRelationshipRefId
               ?? manager?.PrimaryApproverWorker?.PersonRefId;
    }

    private async Task<string?> TryResolveByActorIdAsync(string? actorId, CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(actorId))
        {
            return null;
        }

        string trimmed = actorId.Trim();
        var byRef = await peopleDirectoryService
            .GetPersonByRefIdAsync(trimmed, cancellationToken: cancellationToken)
            .ConfigureAwait(false);
        if (byRef is not null)
        {
            return byRef.PersonRefId;
        }

        var byUser = await peopleDirectoryService
            .GetPersonByUserIdAsync(trimmed, cancellationToken: cancellationToken)
            .ConfigureAwait(false);
        return byUser?.PersonRefId;
    }

    private string? ResolveFallbackUserId(string? createdBy)
    {
        if (currentUser is not null && currentUser.IsAuthenticated())
        {
            Guid userId = currentUser.GetUserId();
            if (userId != Guid.Empty)
            {
                return userId.ToString();
            }
        }

        return string.IsNullOrWhiteSpace(createdBy) ? null : createdBy.Trim();
    }
}

using FSH.Modules.Identity.Contracts.Services;
using Villsource.BuzMag.People.Contracts.Constants;
using Villsource.BuzMag.People.Data;
using Villsource.BuzMag.People.Domain.Transactions;

namespace Villsource.BuzMag.People.Services;

public interface IWorkforceTransactionRecorder
{
    WorkforceTransaction CreateEntry(
        Guid personId,
        string personRefId,
        WorkforceActionType actionType,
        string summary,
        DateTimeOffset effectiveDateUtc,
        Guid? workRelationshipId = null,
        string? workRelationshipRefId = null,
        string? legalEntityRefId = null,
        string? reasonCode = null,
        string? notes = null,
        string? sourceChannel = null,
        string? sourceDocumentRef = null,
        string? approvedByUserId = null,
        Guid? correctionOfTransactionId = null,
        string? correctionOfTransactionRefId = null,
        object? beforeSnapshot = null,
        object? afterSnapshot = null);
}

public sealed class WorkforceTransactionRecorder(
    PeopleDbContext dbContext,
    ICurrentUserService? currentUserService = null) : IWorkforceTransactionRecorder
{
    public WorkforceTransaction CreateEntry(
        Guid personId,
        string personRefId,
        WorkforceActionType actionType,
        string summary,
        DateTimeOffset effectiveDateUtc,
        Guid? workRelationshipId = null,
        string? workRelationshipRefId = null,
        string? legalEntityRefId = null,
        string? reasonCode = null,
        string? notes = null,
        string? sourceChannel = null,
        string? sourceDocumentRef = null,
        string? approvedByUserId = null,
        Guid? correctionOfTransactionId = null,
        string? correctionOfTransactionRefId = null,
        object? beforeSnapshot = null,
        object? afterSnapshot = null)
    {
        string? actorUserId = null;
        if (currentUserService is not null && currentUserService.IsAuthenticated())
        {
            var id = currentUserService.GetUserId();
            if (id != Guid.Empty)
            {
                actorUserId = id.ToString();
            }
        }

        var entry = WorkforceTransaction.Record(
            personId: personId,
            personRefId: personRefId,
            actionType: actionType,
            summary: summary,
            effectiveDateUtc: effectiveDateUtc,
            workRelationshipId: workRelationshipId,
            workRelationshipRefId: workRelationshipRefId,
            legalEntityRefId: legalEntityRefId,
            reasonCode: reasonCode,
            notes: notes,
            sourceChannel: sourceChannel,
            sourceDocumentRef: sourceDocumentRef,
            initiatedByUserId: actorUserId,
            approvedByUserId: approvedByUserId,
            correctionOfTransactionId: correctionOfTransactionId,
            correctionOfTransactionRefId: correctionOfTransactionRefId,
            beforeSnapshot: beforeSnapshot,
            afterSnapshot: afterSnapshot);

        dbContext.WorkforceTransactions.Add(entry);
        return entry;
    }
}

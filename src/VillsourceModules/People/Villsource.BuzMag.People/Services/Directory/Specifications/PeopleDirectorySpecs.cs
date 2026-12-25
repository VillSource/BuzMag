using FSH.Framework.Persistence.Specifications;
using Villsource.BuzMag.People.Contracts.Constants;
using Villsource.BuzMag.People.Domain.PositionAssignments;
using Villsource.BuzMag.People.Domain.WorkRelationships;

namespace Villsource.BuzMag.People.Services.Directory.Specifications;

internal sealed class GetWorkerDirectoryByIdSpec : Specification<WorkRelationship>
{
    public GetWorkerDirectoryByIdSpec(Guid workRelationshipId)
    {
        Where(x => x.Id == workRelationshipId);
        Include("Person.NameHistory");
        Include(x => x.Periods);
        Include(x => x.PositionAssignments);
    }
}

internal sealed class GetWorkerDirectoryByRefIdSpec : Specification<WorkRelationship>
{
    public GetWorkerDirectoryByRefIdSpec(string workRelationshipRefId)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(workRelationshipRefId);
        var trimmed = workRelationshipRefId.Trim();

        Where(x => x.ReferenceId == trimmed);
        Include("Person.NameHistory");
        Include(x => x.Periods);
        Include(x => x.PositionAssignments);
    }
}

internal sealed class GetWorkerDirectoryByCodeSpec : Specification<WorkRelationship>
{
    public GetWorkerDirectoryByCodeSpec(string legalEntityRefId, string workerCode)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(legalEntityRefId);
        ArgumentException.ThrowIfNullOrWhiteSpace(workerCode);
        var leRef = legalEntityRefId.Trim();
        var code = workerCode.Trim().ToUpperInvariant();

        Where(x => x.LegalEntityRefId == leRef && x.WorkerCode == code);
        Include("Person.NameHistory");
        Include(x => x.Periods);
        Include(x => x.PositionAssignments);
    }
}

internal sealed class GetActivePositionAssignmentsByPositionRefsSpec : Specification<PositionAssignment>
{
    public GetActivePositionAssignmentsByPositionRefsSpec(
        IReadOnlyCollection<string> positionRefIds,
        bool includeActing,
        DateTimeOffset asOfUtc)
    {
        ArgumentNullException.ThrowIfNull(positionRefIds);
        var actingKey = PositionAssignmentType.Acting.Key;

        Where(a =>
            positionRefIds.Contains(a.PositionRefId) &&
            (!a.EffectiveTo.HasValue || a.EffectiveTo.Value > a.EffectiveFrom) &&
            a.EffectiveFrom <= asOfUtc &&
            (!a.EffectiveTo.HasValue || a.EffectiveTo.Value > asOfUtc));

        if (!includeActing)
        {
            Where(a => a.AssignmentType != actingKey);
        }

        OrderByDescending(a => a.IsPrimary);
        ThenBy(a => a.EffectiveFrom);
    }
}

internal sealed class GetActiveWorkRelationshipsByIdsSpec : Specification<WorkRelationship>
{
    public GetActiveWorkRelationshipsByIdsSpec(IReadOnlyCollection<Guid> workRelationshipIds)
    {
        ArgumentNullException.ThrowIfNull(workRelationshipIds);

        Where(w => workRelationshipIds.Contains(w.Id) && w.Person != null && w.Person.IsActive);
        Include("Person.NameHistory");
        Include(w => w.Periods);
        Include(w => w.PositionAssignments);
    }
}

internal sealed class GetWorkRelationshipsForRequesterSpec : Specification<WorkRelationship>
{
    public GetWorkRelationshipsForRequesterSpec(string requesterPersonRefId, string? legalEntityRefId)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(requesterPersonRefId);
        var trimmedPersonRef = requesterPersonRefId.Trim();

        Where(w => w.Person != null && w.Person.ReferenceId == trimmedPersonRef && w.Person.IsActive);

        if (!string.IsNullOrWhiteSpace(legalEntityRefId))
        {
            var leRef = legalEntityRefId.Trim();
            Where(w => w.LegalEntityRefId == leRef);
        }

        Include(w => w.Periods);
        Include(w => w.PositionAssignments);
        OrderByDescending(w => w.IsPrimaryRelationship);
        ThenBy(w => w.HireDate);
    }
}

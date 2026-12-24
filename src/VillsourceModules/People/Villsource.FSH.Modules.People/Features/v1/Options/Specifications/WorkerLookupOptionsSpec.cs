using FSH.Framework.Persistence;
using Microsoft.EntityFrameworkCore;
using Villsource.FSH.Modules.People.Contracts.Constants;
using Villsource.FSH.Modules.People.Contracts.v1.Options;
using Villsource.FSH.Modules.People.Domain.WorkRelationships;

namespace Villsource.FSH.Modules.People.Features.v1.Options.Specifications;

internal sealed record WorkerLookupRow(
    string ReferenceId,
    string Label,
    string WorkerType,
    bool IsActive,
    string PersonRefId,
    string LegalEntityRefId,
    string CurrentStatus);

internal sealed class WorkerLookupOptionsSpec : Specification<WorkRelationship, WorkerLookupRow>
{
    public WorkerLookupOptionsSpec(GetWorkerLookupOptionsQuery request, bool useILike = true)
    {
        ArgumentNullException.ThrowIfNull(request);

        if (request.IsActive.HasValue)
        {
            var isActive = request.IsActive.Value;
            Where(w => w.IsActive == isActive);
        }

        if (!string.IsNullOrWhiteSpace(request.LegalEntityRefId))
        {
            var leRef = request.LegalEntityRefId.Trim();
            Where(w => w.LegalEntityRefId == leRef);
        }

        if (!string.IsNullOrWhiteSpace(request.WorkerType))
        {
            var wt = WorkerType.FromKey(request.WorkerType).Key;
            Where(w => w.WorkerType == wt);
        }

        if (!string.IsNullOrWhiteSpace(request.OrgUnitRefId))
        {
            var ouRef = request.OrgUnitRefId.Trim();
            var now = DateTimeOffset.UtcNow;
            Where(w => w.PositionAssignments.Any(a =>
                a.OrgUnitRefId == ouRef &&
                a.EffectiveFrom <= now &&
                (!a.EffectiveTo.HasValue || a.EffectiveTo.Value > now)));
        }

        if (!string.IsNullOrWhiteSpace(request.Keyword))
        {
            var kw = request.Keyword.Trim();
            if (useILike)
            {
                var pattern = $"%{kw}%";
                Where(w =>
                    EF.Functions.ILike(w.WorkerCode, pattern) ||
                    (w.Person != null && (
                        EF.Functions.ILike(w.Person.InternationalFirstName, pattern) ||
                        EF.Functions.ILike(w.Person.InternationalLastName, pattern) ||
                        EF.Functions.ILike(w.Person.FirstName, pattern) ||
                        EF.Functions.ILike(w.Person.LastName, pattern))));
            }
            else
            {
                Where(w =>
                    w.WorkerCode.Contains(kw, StringComparison.OrdinalIgnoreCase) ||
                    (w.Person != null && (
                        w.Person.InternationalFirstName.Contains(kw, StringComparison.OrdinalIgnoreCase) ||
                        w.Person.InternationalLastName.Contains(kw, StringComparison.OrdinalIgnoreCase) ||
                        w.Person.FirstName.Contains(kw, StringComparison.OrdinalIgnoreCase) ||
                        w.Person.LastName.Contains(kw, StringComparison.OrdinalIgnoreCase))));
            }
        }

        OrderBy(w => w.WorkerCode);

        Select(w => new WorkerLookupRow(
            w.ReferenceId,
            w.WorkerCode + " - " + (w.Person != null ? w.Person.InternationalFirstName + " " + w.Person.InternationalLastName : string.Empty),
            w.WorkerType,
            w.IsActive,
            w.Person != null ? w.Person.ReferenceId : string.Empty,
            w.LegalEntityRefId,
            w.CurrentStatus));
    }
}

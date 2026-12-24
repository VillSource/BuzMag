using FSH.Framework.Persistence.Specifications;
using Villsource.BuzMag.Organization.Domain.LegalEntities;

namespace Villsource.BuzMag.Organization.Features.v1.LegalEntities.Specifications;

public sealed class GetLegalEntityByRefIdSpec : Specification<LegalEntity>
{
    public GetLegalEntityByRefIdSpec(string refId)
    {
        Where(e => e.ReferenceId == refId);
        Include(e => e.Branches);
    }
}
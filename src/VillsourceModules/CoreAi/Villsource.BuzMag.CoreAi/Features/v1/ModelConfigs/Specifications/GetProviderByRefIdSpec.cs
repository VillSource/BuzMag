using FSH.Framework.Persistence.Specifications;
using Villsource.BuzMag.CoreAi.Domain.ModelConfigs;

namespace Villsource.BuzMag.CoreAi.Features.v1.ModelConfigs.Specifications;

public sealed class GetProviderByRefIdSpec : Specification<Provider>
{
    public GetProviderByRefIdSpec(string refId)
    {
        Where(e => e.ReferenceId == refId);
        Include(e => e.Models.Where(m => !m.IsDeleted));
    }
}
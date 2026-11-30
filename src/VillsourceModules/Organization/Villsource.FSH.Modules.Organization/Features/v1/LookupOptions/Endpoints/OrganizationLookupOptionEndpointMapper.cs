using Riok.Mapperly.Abstractions;
using Villsource.FSH.Modules.Organization.Contracts.v1.LookupOptions.Queries;

namespace Villsource.FSH.Modules.Organization.Features.v1.LookupOptions.Endpoints;

[Mapper(RequiredMappingStrategy = RequiredMappingStrategy.Target)]
internal static partial class OrganizationLookupOptionEndpointMapper
{
    internal static partial GetOrganizationUnitTypeLookupOptionsQuery ToQuery(
        this GetOrganizationUnitTypeLookupOptionsRequest request);

    internal static partial GetJobGradeLookupOptionsQuery ToQuery(
        this GetJobGradeLookupOptionsRequest request);

    internal static partial GetJobFamilyLookupOptionsQuery ToQuery(
        this GetJobFamilyLookupOptionsRequest request);

    internal static partial GetDocumentTypeLookupOptionsQuery ToQuery(
        this GetDocumentTypeLookupOptionsRequest request);

    internal static partial GetPositionLookupOptionsQuery ToQuery(
        this GetPositionLookupOptionsRequest request);

    internal static partial GetJobLookupOptionsQuery ToQuery(
        this GetJobLookupOptionsRequest request);

    internal static partial GetCostCenterLookupOptionsQuery ToQuery(
        this GetCostCenterLookupOptionsRequest request);

    internal static partial GetOrganizationUnitLookupOptionsQuery ToQuery(
        this GetOrganizationUnitLookupOptionsRequest request);

    internal static partial GetLegalEntityLookupOptionsQuery ToQuery(
        this GetLegalEntityLookupOptionsRequest request);
}

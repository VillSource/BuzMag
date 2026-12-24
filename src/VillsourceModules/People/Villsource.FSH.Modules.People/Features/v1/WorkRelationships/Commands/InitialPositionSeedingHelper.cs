using Villsource.FSH.Modules.Organization.Contracts.v1.LegalEntities.Dtos;
using Villsource.FSH.Modules.People.Contracts.Constants;
using Villsource.FSH.Modules.People.Contracts.v1.WorkRelationships;
using Villsource.FSH.Modules.People.Domain.WorkRelationships;
using Villsource.FSH.Modules.People.Services;

namespace Villsource.FSH.Modules.People.Features.v1.WorkRelationships.Commands;

internal static class InitialPositionSeedingHelper
{
    public static async Task AssignInitialPrimaryPositionAsync(
        WorkRelationship wr,
        string personRefId,
        LegalEntityDetailDto legalEntity,
        InitialPositionSeedInput initialPosition,
        string defaultReason,
        IOrganizationReferenceValidator orgValidator,
        CancellationToken cancellationToken)
    {
        var pos = await orgValidator
            .RequireActivePositionInLegalEntityAsync(initialPosition.PositionRefId, legalEntity.RefId, cancellationToken)
            .ConfigureAwait(false);

        await orgValidator
            .ValidateOptionalTaxBranchInLegalEntityAsync(legalEntity, initialPosition.WorkLocationTaxBranchRefId)
            .ConfigureAwait(false);

        wr.AssignPosition(
            personRefId: personRefId,
            orgUnitRefId: pos.OrgUnitRefId!,
            positionRefId: pos.RefId,
            positionCode: pos.Code,
            positionTitle: pos.InternationalTitle,
            assignmentType: PositionAssignmentType.Primary.Key,
            isPrimary: true,
            effectiveFromUtc: wr.HireDate,
            effectiveToUtc: wr.ExpectedEndDate,
            ftePercentage: initialPosition.FtePercentage,
            defaultCostCenterRefId: pos.CostCenter?.RefId,
            workLocationTaxBranchRefId: initialPosition.WorkLocationTaxBranchRefId ?? pos.WorkLocationTaxBranchRefId,
            reason: initialPosition.Reason ?? defaultReason);
    }
}

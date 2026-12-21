using FSH.Framework.Core.Exceptions;
using Mediator;
using Villsource.FSH.Modules.Organization.Contracts.v1.CostCenters.Dtos;
using Villsource.FSH.Modules.Organization.Contracts.v1.CostCenters.Queries;
using Villsource.FSH.Modules.Organization.Contracts.v1.LegalEntities.Dtos;
using Villsource.FSH.Modules.Organization.Contracts.v1.LegalEntities.Queries;
using Villsource.FSH.Modules.Organization.Contracts.v1.Positions.Dtos;
using Villsource.FSH.Modules.Organization.Contracts.v1.Positions.Queries;

namespace Villsource.FSH.Modules.People.Services;

public interface IOrganizationReferenceValidator
{
    Task<LegalEntityDetailDto> RequireLegalEntityAsync(
        string legalEntityRefId,
        CancellationToken cancellationToken = default);

    Task<PositionDetailDto> RequireActivePositionInLegalEntityAsync(
        string positionRefId,
        string expectedLegalEntityRefId,
        CancellationToken cancellationToken = default);

    Task<CostCenterDetailDto> RequireActiveCostCenterInLegalEntityAsync(
        string costCenterRefId,
        string expectedLegalEntityRefId,
        CancellationToken cancellationToken = default);

    Task ValidateOptionalTaxBranchInLegalEntityAsync(
        LegalEntityDetailDto legalEntity,
        string? taxBranchRefId);
}

public sealed class OrganizationReferenceValidator(ISender mediator) : IOrganizationReferenceValidator
{
    public async Task<LegalEntityDetailDto> RequireLegalEntityAsync(
        string legalEntityRefId,
        CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(legalEntityRefId);
        return await mediator
            .Send(new GetLegalEntityByRefIdQuery(legalEntityRefId.Trim()), cancellationToken)
            .ConfigureAwait(false);
    }

    public async Task<PositionDetailDto> RequireActivePositionInLegalEntityAsync(
        string positionRefId,
        string expectedLegalEntityRefId,
        CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(positionRefId);
        ArgumentException.ThrowIfNullOrWhiteSpace(expectedLegalEntityRefId);

        var pos = await mediator
            .Send(new GetPositionByRefIdQuery(positionRefId.Trim()), cancellationToken)
            .ConfigureAwait(false);

        if (!pos.IsActive)
        {
            throw new InvalidOperationException($"Position '{pos.Code}' ('{pos.RefId}') is inactive.");
        }

        if (!string.Equals(pos.LegalEntityRefId, expectedLegalEntityRefId.Trim(), StringComparison.Ordinal))
        {
            throw new InvalidOperationException(
                $"Position '{pos.Code}' belongs to legal entity '{pos.LegalEntityRefId}', not '{expectedLegalEntityRefId}'.");
        }

        if (string.IsNullOrWhiteSpace(pos.OrgUnitRefId))
        {
            throw new InvalidOperationException($"Position '{pos.Code}' does not have an assigned Organization Unit.");
        }

        return pos;
    }

    public async Task<CostCenterDetailDto> RequireActiveCostCenterInLegalEntityAsync(
        string costCenterRefId,
        string expectedLegalEntityRefId,
        CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(costCenterRefId);
        ArgumentException.ThrowIfNullOrWhiteSpace(expectedLegalEntityRefId);

        var cc = await mediator
            .Send(new GetCostCenterByRefIdQuery(costCenterRefId.Trim()), cancellationToken)
            .ConfigureAwait(false);

        if (!cc.IsActive)
        {
            throw new InvalidOperationException($"Cost Center '{cc.Code}' ('{cc.RefId}') is inactive.");
        }

        if (!string.Equals(cc.LegalEntityRefId, expectedLegalEntityRefId.Trim(), StringComparison.Ordinal))
        {
            throw new InvalidOperationException(
                $"Cost Center '{cc.Code}' belongs to legal entity '{cc.LegalEntityRefId}', not '{expectedLegalEntityRefId}'.");
        }

        return cc;
    }

    public Task ValidateOptionalTaxBranchInLegalEntityAsync(
        LegalEntityDetailDto legalEntity,
        string? taxBranchRefId)
    {
        ArgumentNullException.ThrowIfNull(legalEntity);
        if (string.IsNullOrWhiteSpace(taxBranchRefId))
        {
            return Task.CompletedTask;
        }

        var trimmed = taxBranchRefId.Trim();
        var branch = legalEntity.Branches.FirstOrDefault(b => b.RefId == trimmed);
        if (branch is null)
        {
            throw new NotFoundException($"Tax branch '{trimmed}' was not found on legal entity '{legalEntity.Code}'.");
        }

        if (!branch.IsActive)
        {
            throw new InvalidOperationException($"Tax branch '{branch.BranchCode}' is closed/inactive.");
        }

        return Task.CompletedTask;
    }
}

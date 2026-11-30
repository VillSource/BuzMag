using FSH.Framework.Persistence;
using FSH.Framework.Shared.Persistence;
using Mediator;
using Villsource.FSH.Modules.Organization.Contracts.v1.LookupOptions.Queries;
using Villsource.FSH.Modules.Organization.Data;
using Villsource.FSH.Modules.Organization.Features.v1.LookupOptions.Specifications;
using Villsource.ObjectValue;

namespace Villsource.FSH.Modules.Organization.Features.v1.LookupOptions.Queries;

internal static class LookupOptionExecutionHelper
{
    internal static bool UseCaseInsensitiveLike(OrganizationDbContext dbContext) =>
        dbContext.Database.ProviderName?.Contains("InMemory", StringComparison.OrdinalIgnoreCase) != true;

    internal static async ValueTask<PagedResponse<UnifiedOptionItemDto>> ExecuteAsync<TEntity>(
        IQueryable<TEntity> source,
        Specification<TEntity, LookupOptionRow> specification,
        IPagedQuery pagination,
        CancellationToken cancellationToken)
        where TEntity : class
    {
        var pagedRows = await source
            .ApplySpecification(specification)
            .ToPagedResponseAsync(pagination, cancellationToken)
            .ConfigureAwait(false);

        return new PagedResponse<UnifiedOptionItemDto>
        {
            Items = pagedRows.Items.Select(MapToOptionItem).ToList(),
            PageNumber = pagedRows.PageNumber,
            PageSize = pagedRows.PageSize,
            TotalCount = pagedRows.TotalCount,
            TotalPages = pagedRows.TotalPages
        };
    }

    private static UnifiedOptionItemDto MapToOptionItem(LookupOptionRow row)
    {
        var metadata = new Dictionary<string, object>();

        AddIfNotNull(metadata, "code", row.Code);
        AddIfNotNull(metadata, "internationalName", row.InternationalName);
        AddIfNotNull(metadata, "moduleName", row.ModuleName);
        AddIfNotNull(metadata, "hierarchyLevel", row.HierarchyLevel);
        AddIfNotNull(metadata, "rankOrder", row.RankOrder);
        AddIfNotNull(metadata, "jobLevelCategory", row.JobLevelCategory?.Key);
        AddIfNotNull(metadata, "legalEntityRefId", row.LegalEntityRefId);
        AddIfNotNull(metadata, "orgUnitRefId", row.OrgUnitRefId);
        AddIfNotNull(metadata, "jobFamilyRefId", row.JobFamilyRefId);
        AddIfNotNull(metadata, "jobFamilyCode", row.JobFamilyCode);
        AddIfNotNull(metadata, "jobFamilyName", row.JobFamilyName);
        AddIfNotNull(metadata, "defaultJobGradeRefId", row.DefaultJobGradeRefId);
        AddIfNotNull(metadata, "jobGradeCode", row.JobGradeCode);
        AddIfNotNull(metadata, "jobGradeRankOrder", row.JobGradeRankOrder);
        AddIfNotNull(metadata, "organizationUnitTypeRefId", row.OrganizationUnitTypeRefId);
        AddIfNotNull(metadata, "organizationUnitTypeCode", row.OrganizationUnitTypeCode);
        AddIfNotNull(metadata, "depth", row.Depth);
        AddIfNotNull(metadata, "hierarchyPath", row.HierarchyPath);
        AddIfNotNull(metadata, "functionType", row.FunctionType?.Key);
        AddIfNotNull(metadata, "countryCode", row.CountryCode);
        AddIfNotNull(metadata, "baseCurrency", row.BaseCurrency);
        AddIfNotNull(metadata, "isPrimaryLeadership", row.IsPrimaryLeadership);
        AddIfNotNull(metadata, "isPostingBlocked", row.IsPostingBlocked);
        AddIfNotNull(metadata, "isActive", row.IsActive);

        return new UnifiedOptionItemDto(
            Value: row.Value,
            Label: row.Label,
            Description: row.Description,
            Disable: row.Disable,
            Metadata: metadata);
    }

    private static void AddIfNotNull(Dictionary<string, object> metadata, string key, object? value)
    {
        if (value is not null)
        {
            metadata[key] = value;
        }
    }
}

public sealed class GetOrganizationUnitTypeLookupOptionsQueryHandler(OrganizationDbContext dbContext)
    : IRequestHandler<GetOrganizationUnitTypeLookupOptionsQuery, PagedResponse<UnifiedOptionItemDto>>
{
    public ValueTask<PagedResponse<UnifiedOptionItemDto>> Handle(
        GetOrganizationUnitTypeLookupOptionsQuery request,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(request);

        return LookupOptionExecutionHelper.ExecuteAsync(
            dbContext.OrganizationUnitTypes,
            new OrganizationUnitTypeLookupOptionsSpec(request, LookupOptionExecutionHelper.UseCaseInsensitiveLike(dbContext)),
            request,
            cancellationToken);
    }
}

public sealed class GetJobGradeLookupOptionsQueryHandler(OrganizationDbContext dbContext)
    : IRequestHandler<GetJobGradeLookupOptionsQuery, PagedResponse<UnifiedOptionItemDto>>
{
    public ValueTask<PagedResponse<UnifiedOptionItemDto>> Handle(
        GetJobGradeLookupOptionsQuery request,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(request);

        return LookupOptionExecutionHelper.ExecuteAsync(
            dbContext.JobGrades,
            new JobGradeLookupOptionsSpec(request, LookupOptionExecutionHelper.UseCaseInsensitiveLike(dbContext)),
            request,
            cancellationToken);
    }
}

public sealed class GetJobFamilyLookupOptionsQueryHandler(OrganizationDbContext dbContext)
    : IRequestHandler<GetJobFamilyLookupOptionsQuery, PagedResponse<UnifiedOptionItemDto>>
{
    public ValueTask<PagedResponse<UnifiedOptionItemDto>> Handle(
        GetJobFamilyLookupOptionsQuery request,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(request);

        return LookupOptionExecutionHelper.ExecuteAsync(
            dbContext.JobFamilies,
            new JobFamilyLookupOptionsSpec(request, LookupOptionExecutionHelper.UseCaseInsensitiveLike(dbContext)),
            request,
            cancellationToken);
    }
}

public sealed class GetDocumentTypeLookupOptionsQueryHandler(OrganizationDbContext dbContext)
    : IRequestHandler<GetDocumentTypeLookupOptionsQuery, PagedResponse<UnifiedOptionItemDto>>
{
    public ValueTask<PagedResponse<UnifiedOptionItemDto>> Handle(
        GetDocumentTypeLookupOptionsQuery request,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(request);

        return LookupOptionExecutionHelper.ExecuteAsync(
            dbContext.DocumentTypes,
            new DocumentTypeLookupOptionsSpec(request, LookupOptionExecutionHelper.UseCaseInsensitiveLike(dbContext)),
            request,
            cancellationToken);
    }
}

public sealed class GetPositionLookupOptionsQueryHandler(OrganizationDbContext dbContext)
    : IRequestHandler<GetPositionLookupOptionsQuery, PagedResponse<UnifiedOptionItemDto>>
{
    public ValueTask<PagedResponse<UnifiedOptionItemDto>> Handle(
        GetPositionLookupOptionsQuery request,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(request);

        return LookupOptionExecutionHelper.ExecuteAsync(
            dbContext.Positions,
            new PositionLookupOptionsSpec(request, LookupOptionExecutionHelper.UseCaseInsensitiveLike(dbContext)),
            request,
            cancellationToken);
    }
}

public sealed class GetJobLookupOptionsQueryHandler(OrganizationDbContext dbContext)
    : IRequestHandler<GetJobLookupOptionsQuery, PagedResponse<UnifiedOptionItemDto>>
{
    public ValueTask<PagedResponse<UnifiedOptionItemDto>> Handle(
        GetJobLookupOptionsQuery request,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(request);

        return LookupOptionExecutionHelper.ExecuteAsync(
            dbContext.Jobs,
            new JobLookupOptionsSpec(request, LookupOptionExecutionHelper.UseCaseInsensitiveLike(dbContext)),
            request,
            cancellationToken);
    }
}

public sealed class GetCostCenterLookupOptionsQueryHandler(OrganizationDbContext dbContext)
    : IRequestHandler<GetCostCenterLookupOptionsQuery, PagedResponse<UnifiedOptionItemDto>>
{
    public ValueTask<PagedResponse<UnifiedOptionItemDto>> Handle(
        GetCostCenterLookupOptionsQuery request,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(request);

        return LookupOptionExecutionHelper.ExecuteAsync(
            dbContext.CostCenters,
            new CostCenterLookupOptionsSpec(request, LookupOptionExecutionHelper.UseCaseInsensitiveLike(dbContext)),
            request,
            cancellationToken);
    }
}

public sealed class GetOrganizationUnitLookupOptionsQueryHandler(OrganizationDbContext dbContext)
    : IRequestHandler<GetOrganizationUnitLookupOptionsQuery, PagedResponse<UnifiedOptionItemDto>>
{
    public ValueTask<PagedResponse<UnifiedOptionItemDto>> Handle(
        GetOrganizationUnitLookupOptionsQuery request,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(request);

        return LookupOptionExecutionHelper.ExecuteAsync(
            dbContext.OrganizationUnits,
            new OrganizationUnitLookupOptionsSpec(request, LookupOptionExecutionHelper.UseCaseInsensitiveLike(dbContext)),
            request,
            cancellationToken);
    }
}

public sealed class GetLegalEntityLookupOptionsQueryHandler(OrganizationDbContext dbContext)
    : IRequestHandler<GetLegalEntityLookupOptionsQuery, PagedResponse<UnifiedOptionItemDto>>
{
    public ValueTask<PagedResponse<UnifiedOptionItemDto>> Handle(
        GetLegalEntityLookupOptionsQuery request,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(request);

        return LookupOptionExecutionHelper.ExecuteAsync(
            dbContext.LegalEntities,
            new LegalEntityLookupOptionsSpec(request, LookupOptionExecutionHelper.UseCaseInsensitiveLike(dbContext)),
            request,
            cancellationToken);
    }
}

using Mediator;
using Villsource.FSH.Modules.Organization.Contracts.Constants;
using Villsource.FSH.Modules.Organization.Contracts.v1.EnumOptions.Queries;
using Villsource.ObjectValue;

namespace Villsource.FSH.Modules.Organization.Features.v1.EnumOptions.Queries;

internal static class EnumOptionQueryHelper
{
    internal static IReadOnlyList<UnifiedOptionItemDto> FilterByKeyword(
        IEnumerable<UnifiedOptionItemDto> items,
        string? keyword)
    {
        if (string.IsNullOrWhiteSpace(keyword))
        {
            return items.ToList();
        }

        string normalized = keyword.Trim();
        return items.Where(item =>
                item.Label.Contains(normalized, StringComparison.OrdinalIgnoreCase) ||
                item.Value.Contains(normalized, StringComparison.OrdinalIgnoreCase))
            .ToList();
    }
}

public sealed class GetCostCenterFunctionTypeEnumOptionsQueryHandler
    : IRequestHandler<GetCostCenterFunctionTypeEnumOptionsQuery, IReadOnlyList<UnifiedOptionItemDto>>
{
    public ValueTask<IReadOnlyList<UnifiedOptionItemDto>> Handle(
        GetCostCenterFunctionTypeEnumOptionsQuery request,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(request);

        var items = CostCenterFunctionType.Items.Select(item => new UnifiedOptionItemDto(
            Value: item.Key,
            Label: item.DisplayName,
            Description: item.FinancialStatementLine,
            Disable: false,
            Metadata: new Dictionary<string, object>
            {
                ["key"] = item.Key,
                ["financialStatementLine"] = item.FinancialStatementLine,
                ["isDirectOperatingCost"] = item.IsDirectOperatingCost,
                ["requiresPeriodEndAllocation"] = item.RequiresPeriodEndAllocation
            }));

        return ValueTask.FromResult(EnumOptionQueryHelper.FilterByKeyword(items, request.Keyword));
    }
}

public sealed class GetDocumentTypeEnumOptionsQueryHandler
    : IRequestHandler<GetDocumentTypeEnumOptionsQuery, IReadOnlyList<UnifiedOptionItemDto>>
{
    public ValueTask<IReadOnlyList<UnifiedOptionItemDto>> Handle(
        GetDocumentTypeEnumOptionsQuery request,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(request);

        var items = DocumentTypeConstants.All
            .OrderBy(item => item.ModuleName, StringComparer.Ordinal)
            .ThenBy(item => item.Code, StringComparer.Ordinal)
            .Select(item => new UnifiedOptionItemDto(
                Value: item.Code,
                Label: item.Name,
                Description: item.Description,
                Disable: false,
                Metadata: new Dictionary<string, object>
                {
                    ["code"] = item.Code,
                    ["moduleName"] = item.ModuleName
                }));

        return ValueTask.FromResult(EnumOptionQueryHelper.FilterByKeyword(items, request.Keyword));
    }
}

public sealed class GetJobLevelCategoryEnumOptionsQueryHandler
    : IRequestHandler<GetJobLevelCategoryEnumOptionsQuery, IReadOnlyList<UnifiedOptionItemDto>>
{
    public ValueTask<IReadOnlyList<UnifiedOptionItemDto>> Handle(
        GetJobLevelCategoryEnumOptionsQuery request,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(request);

        var items = JobLevelCategory.Items
            .OrderBy(item => item.SortOrder)
            .Select(item => new UnifiedOptionItemDto(
                Value: item.Key,
                Label: item.DisplayName,
                Description: null,
                Disable: false,
                Metadata: new Dictionary<string, object>
                {
                    ["key"] = item.Key,
                    ["sortOrder"] = item.SortOrder
                }));

        return ValueTask.FromResult(EnumOptionQueryHelper.FilterByKeyword(items, request.Keyword));
    }
}

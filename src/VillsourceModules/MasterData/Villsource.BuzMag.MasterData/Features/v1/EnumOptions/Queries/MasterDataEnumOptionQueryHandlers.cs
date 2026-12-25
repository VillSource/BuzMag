using Mediator;
using Villsource.BuzMag.MasterData.Contracts.Constants;
using Villsource.BuzMag.MasterData.Contracts.v1.EnumOptions.Queries;
using Villsource.ObjectValue;

namespace Villsource.BuzMag.MasterData.Features.v1.EnumOptions.Queries;

internal static class MasterDataEnumHelper
{
    internal static IReadOnlyList<UnifiedOptionItemDto> FilterByKeyword(
        IEnumerable<UnifiedOptionItemDto> items,
        string? keyword)
    {
        if (string.IsNullOrWhiteSpace(keyword)) return items.ToList();
        string norm = keyword.Trim();
        return items.Where(i =>
                i.Value.Contains(norm, StringComparison.OrdinalIgnoreCase) ||
                i.Label.Contains(norm, StringComparison.OrdinalIgnoreCase) ||
                (i.Description?.Contains(norm, StringComparison.OrdinalIgnoreCase) == true))
            .ToList();
    }
}

public sealed class GetExchangeRateTypeEnumOptionsQueryHandler : IRequestHandler<GetExchangeRateTypeEnumOptionsQuery, IReadOnlyList<UnifiedOptionItemDto>>
{
    public ValueTask<IReadOnlyList<UnifiedOptionItemDto>> Handle(GetExchangeRateTypeEnumOptionsQuery request, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(request);
        var items = ExchangeRateType.Items.OrderBy(i => i.SortOrder).Select(i => new UnifiedOptionItemDto(
            i.Key, i.DisplayName, i.Description, false,
            new Dictionary<string, object> { ["key"] = i.Key, ["sortOrder"] = i.SortOrder }));
        return ValueTask.FromResult(MasterDataEnumHelper.FilterByKeyword(items, request.Keyword));
    }
}

public sealed class GetUomDimensionEnumOptionsQueryHandler : IRequestHandler<GetUomDimensionEnumOptionsQuery, IReadOnlyList<UnifiedOptionItemDto>>
{
    public ValueTask<IReadOnlyList<UnifiedOptionItemDto>> Handle(GetUomDimensionEnumOptionsQuery request, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(request);
        var items = UomDimension.Items.OrderBy(i => i.SortOrder).Select(i => new UnifiedOptionItemDto(
            i.Key, i.DisplayName, i.Description, false,
            new Dictionary<string, object> { ["key"] = i.Key, ["siBaseSymbol"] = i.SiBaseSymbol, ["sortOrder"] = i.SortOrder }));
        return ValueTask.FromResult(MasterDataEnumHelper.FilterByKeyword(items, request.Keyword));
    }
}

public sealed class GetTaxTypeEnumOptionsQueryHandler : IRequestHandler<GetTaxTypeEnumOptionsQuery, IReadOnlyList<UnifiedOptionItemDto>>
{
    public ValueTask<IReadOnlyList<UnifiedOptionItemDto>> Handle(GetTaxTypeEnumOptionsQuery request, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(request);
        var items = TaxType.Items.OrderBy(i => i.SortOrder).Select(i => new UnifiedOptionItemDto(
            i.Key, i.DisplayName, i.Description, false,
            new Dictionary<string, object> { ["key"] = i.Key, ["isWithholding"] = i.IsWithholding, ["allowsInclusive"] = i.AllowsInclusive, ["sortOrder"] = i.SortOrder }));
        return ValueTask.FromResult(MasterDataEnumHelper.FilterByKeyword(items, request.Keyword));
    }
}

public sealed class GetPaymentMethodCategoryEnumOptionsQueryHandler : IRequestHandler<GetPaymentMethodCategoryEnumOptionsQuery, IReadOnlyList<UnifiedOptionItemDto>>
{
    public ValueTask<IReadOnlyList<UnifiedOptionItemDto>> Handle(GetPaymentMethodCategoryEnumOptionsQuery request, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(request);
        var items = PaymentMethodCategory.Items.OrderBy(i => i.SortOrder).Select(i => new UnifiedOptionItemDto(
            i.Key, i.DisplayName, i.Description, false,
            new Dictionary<string, object> { ["key"] = i.Key, ["defaultRequiresBank"] = i.DefaultRequiresBank, ["defaultRequiresRefNo"] = i.DefaultRequiresRefNo, ["sortOrder"] = i.SortOrder }));
        return ValueTask.FromResult(MasterDataEnumHelper.FilterByKeyword(items, request.Keyword));
    }
}

public sealed class GetRegionTypeEnumOptionsQueryHandler : IRequestHandler<GetRegionTypeEnumOptionsQuery, IReadOnlyList<UnifiedOptionItemDto>>
{
    public ValueTask<IReadOnlyList<UnifiedOptionItemDto>> Handle(GetRegionTypeEnumOptionsQuery request, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(request);
        var items = RegionType.Items.OrderBy(i => i.SortOrder).Select(i => new UnifiedOptionItemDto(
            i.Key, i.DisplayName, i.Description, false,
            new Dictionary<string, object> { ["key"] = i.Key, ["defaultHierarchyLevel"] = i.DefaultHierarchyLevel, ["sortOrder"] = i.SortOrder }));
        return ValueTask.FromResult(MasterDataEnumHelper.FilterByKeyword(items, request.Keyword));
    }
}

public sealed class GetRoundingModeEnumOptionsQueryHandler : IRequestHandler<GetRoundingModeEnumOptionsQuery, IReadOnlyList<UnifiedOptionItemDto>>
{
    public ValueTask<IReadOnlyList<UnifiedOptionItemDto>> Handle(GetRoundingModeEnumOptionsQuery request, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(request);
        var items = RoundingMode.Items.OrderBy(i => i.SortOrder).Select(i => new UnifiedOptionItemDto(
            i.Key, i.DisplayName, i.Description, false,
            new Dictionary<string, object> { ["key"] = i.Key, ["midpointRoundingName"] = i.MidpointRounding.ToString(), ["example"] = i.Example }));
        return ValueTask.FromResult(MasterDataEnumHelper.FilterByKeyword(items, request.Keyword));
    }
}

public sealed class GetSequenceResetPolicyEnumOptionsQueryHandler : IRequestHandler<GetSequenceResetPolicyEnumOptionsQuery, IReadOnlyList<UnifiedOptionItemDto>>
{
    public ValueTask<IReadOnlyList<UnifiedOptionItemDto>> Handle(GetSequenceResetPolicyEnumOptionsQuery request, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(request);
        var items = SequenceResetPolicy.Items.OrderBy(i => i.SortOrder).Select(i => new UnifiedOptionItemDto(
            i.Key, i.DisplayName, i.Description, false,
            new Dictionary<string, object> { ["key"] = i.Key, ["exampleBucketKey"] = i.ExampleBucketKey, ["usesFiscalMonth"] = i.UsesFiscalMonth, ["usesDayOfWeek"] = i.UsesDayOfWeek, ["sortOrder"] = i.SortOrder }));
        return ValueTask.FromResult(MasterDataEnumHelper.FilterByKeyword(items, request.Keyword));
    }
}

public sealed class GetSequenceOverflowPolicyEnumOptionsQueryHandler : IRequestHandler<GetSequenceOverflowPolicyEnumOptionsQuery, IReadOnlyList<UnifiedOptionItemDto>>
{
    public ValueTask<IReadOnlyList<UnifiedOptionItemDto>> Handle(GetSequenceOverflowPolicyEnumOptionsQuery request, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(request);
        var items = SequenceOverflowPolicy.Items.Select(i => new UnifiedOptionItemDto(
            i.Key, i.DisplayName, i.Description, false,
            new Dictionary<string, object> { ["key"] = i.Key }));
        return ValueTask.FromResult(MasterDataEnumHelper.FilterByKeyword(items, request.Keyword));
    }
}

public sealed class GetSequenceTemplateTokenEnumOptionsQueryHandler : IRequestHandler<GetSequenceTemplateTokenEnumOptionsQuery, IReadOnlyList<UnifiedOptionItemDto>>
{
    public ValueTask<IReadOnlyList<UnifiedOptionItemDto>> Handle(GetSequenceTemplateTokenEnumOptionsQuery request, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(request);
        var items = SequenceTemplateTokens.All.Select(t => new UnifiedOptionItemDto(
            t.Token, t.Token, t.Description, false,
            new Dictionary<string, object> { ["token"] = t.Token, ["category"] = t.Category, ["sampleOutput"] = t.SampleOutput, ["requiresParameter"] = t.RequiresParameter }));
        return ValueTask.FromResult(MasterDataEnumHelper.FilterByKeyword(items, request.Keyword));
    }
}

public sealed class GetGenderEnumOptionsQueryHandler : IRequestHandler<GetGenderEnumOptionsQuery, IReadOnlyList<UnifiedOptionItemDto>>
{
    public ValueTask<IReadOnlyList<UnifiedOptionItemDto>> Handle(GetGenderEnumOptionsQuery request, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(request);
        var items = Gender.Items.OrderBy(i => i.SortOrder).Select(i => new UnifiedOptionItemDto(
            i.Key, i.DisplayName, null, false,
            new Dictionary<string, object> { ["key"] = i.Key, ["sortOrder"] = i.SortOrder }));
        return ValueTask.FromResult(MasterDataEnumHelper.FilterByKeyword(items, request.Keyword));
    }
}

public sealed class GetIdentificationTypeEnumOptionsQueryHandler : IRequestHandler<GetIdentificationTypeEnumOptionsQuery, IReadOnlyList<UnifiedOptionItemDto>>
{
    public ValueTask<IReadOnlyList<UnifiedOptionItemDto>> Handle(GetIdentificationTypeEnumOptionsQuery request, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(request);
        var items = IdentificationType.Items.OrderBy(i => i.SortOrder).Select(i => new UnifiedOptionItemDto(
            i.Key, i.DisplayName, null, false,
            new Dictionary<string, object> { ["key"] = i.Key, ["sortOrder"] = i.SortOrder }));
        return ValueTask.FromResult(MasterDataEnumHelper.FilterByKeyword(items, request.Keyword));
    }
}

public sealed class GetCostCenterFunctionTypeEnumOptionsQueryHandler : IRequestHandler<GetCostCenterFunctionTypeEnumOptionsQuery, IReadOnlyList<UnifiedOptionItemDto>>
{
    public ValueTask<IReadOnlyList<UnifiedOptionItemDto>> Handle(GetCostCenterFunctionTypeEnumOptionsQuery request, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(request);
        var items = CostCenterFunctionType.Items.Select(i => new UnifiedOptionItemDto(
            i.Key, i.DisplayName, i.FinancialStatementLine, false,
            new Dictionary<string, object>
            {
                ["key"] = i.Key,
                ["financialStatementLine"] = i.FinancialStatementLine,
                ["isDirectOperatingCost"] = i.IsDirectOperatingCost,
                ["requiresPeriodEndAllocation"] = i.RequiresPeriodEndAllocation
            }));
        return ValueTask.FromResult(MasterDataEnumHelper.FilterByKeyword(items, request.Keyword));
    }
}

public sealed class GetHolidayTypeEnumOptionsQueryHandler : IRequestHandler<GetHolidayTypeEnumOptionsQuery, IReadOnlyList<UnifiedOptionItemDto>>
{
    public ValueTask<IReadOnlyList<UnifiedOptionItemDto>> Handle(GetHolidayTypeEnumOptionsQuery request, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(request);
        var items = HolidayType.Items.OrderBy(i => i.SortOrder).Select(i => new UnifiedOptionItemDto(
            i.Key, i.DisplayName, i.Description, false,
            new Dictionary<string, object> { ["key"] = i.Key, ["sortOrder"] = i.SortOrder }));
        return ValueTask.FromResult(MasterDataEnumHelper.FilterByKeyword(items, request.Keyword));
    }
}

using Mediator;
using Villsource.ObjectValue;

namespace Villsource.BuzMag.MasterData.Contracts.v1.EnumOptions.Queries;

public sealed record GetExchangeRateTypeEnumOptionsQuery(string? Keyword = null)
    : IRequest<IReadOnlyList<UnifiedOptionItemDto>>;

public sealed record GetUomDimensionEnumOptionsQuery(string? Keyword = null)
    : IRequest<IReadOnlyList<UnifiedOptionItemDto>>;

public sealed record GetTaxTypeEnumOptionsQuery(string? Keyword = null)
    : IRequest<IReadOnlyList<UnifiedOptionItemDto>>;

public sealed record GetPaymentMethodCategoryEnumOptionsQuery(string? Keyword = null)
    : IRequest<IReadOnlyList<UnifiedOptionItemDto>>;

public sealed record GetRegionTypeEnumOptionsQuery(string? Keyword = null)
    : IRequest<IReadOnlyList<UnifiedOptionItemDto>>;

public sealed record GetRoundingModeEnumOptionsQuery(string? Keyword = null)
    : IRequest<IReadOnlyList<UnifiedOptionItemDto>>;

public sealed record GetSequenceResetPolicyEnumOptionsQuery(string? Keyword = null)
    : IRequest<IReadOnlyList<UnifiedOptionItemDto>>;

public sealed record GetSequenceOverflowPolicyEnumOptionsQuery(string? Keyword = null)
    : IRequest<IReadOnlyList<UnifiedOptionItemDto>>;

public sealed record GetSequenceTemplateTokenEnumOptionsQuery(string? Keyword = null)
    : IRequest<IReadOnlyList<UnifiedOptionItemDto>>;

public sealed record GetGenderEnumOptionsQuery(string? Keyword = null)
    : IRequest<IReadOnlyList<UnifiedOptionItemDto>>;

public sealed record GetIdentificationTypeEnumOptionsQuery(string? Keyword = null)
    : IRequest<IReadOnlyList<UnifiedOptionItemDto>>;

public sealed record GetCostCenterFunctionTypeEnumOptionsQuery(string? Keyword = null)
    : IRequest<IReadOnlyList<UnifiedOptionItemDto>>;

public sealed record GetHolidayTypeEnumOptionsQuery(string? Keyword = null)
    : IRequest<IReadOnlyList<UnifiedOptionItemDto>>;

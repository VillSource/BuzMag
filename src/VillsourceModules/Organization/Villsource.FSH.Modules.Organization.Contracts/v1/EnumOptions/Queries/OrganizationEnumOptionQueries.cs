using Mediator;
using Villsource.ObjectValue;

namespace Villsource.FSH.Modules.Organization.Contracts.v1.EnumOptions.Queries;

public sealed record GetCostCenterFunctionTypeEnumOptionsQuery(
    string? Keyword = null) : IRequest<IReadOnlyList<UnifiedOptionItemDto>>;

public sealed record GetDocumentTypeEnumOptionsQuery(
    string? Keyword = null) : IRequest<IReadOnlyList<UnifiedOptionItemDto>>;

public sealed record GetJobLevelCategoryEnumOptionsQuery(
    string? Keyword = null) : IRequest<IReadOnlyList<UnifiedOptionItemDto>>;

using Mediator;
using Villsource.ObjectValue;

namespace Villsource.BuzMag.Leave.Contracts.v1.EnumOptions;

public sealed record GetLeaveUnitTypeEnumOptionsQuery(string? Keyword = null)
    : IRequest<IReadOnlyList<UnifiedOptionItemDto>>;

public sealed record GetLeaveDayPortionEnumOptionsQuery(string? Keyword = null)
    : IRequest<IReadOnlyList<UnifiedOptionItemDto>>;

public sealed record GetAccrualTypeEnumOptionsQuery(string? Keyword = null)
    : IRequest<IReadOnlyList<UnifiedOptionItemDto>>;

public sealed record GetLeaveLedgerTransactionTypeEnumOptionsQuery(string? Keyword = null)
    : IRequest<IReadOnlyList<UnifiedOptionItemDto>>;

public sealed record GetLeaveRequestStatusEnumOptionsQuery(string? Keyword = null)
    : IRequest<IReadOnlyList<UnifiedOptionItemDto>>;

public sealed record GetWorkflowDispatchStatusEnumOptionsQuery(string? Keyword = null)
    : IRequest<IReadOnlyList<UnifiedOptionItemDto>>;

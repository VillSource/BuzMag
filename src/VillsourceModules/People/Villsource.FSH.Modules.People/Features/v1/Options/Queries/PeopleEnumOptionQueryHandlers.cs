using Mediator;
using Villsource.FSH.Modules.People.Contracts.Constants;
using Villsource.FSH.Modules.People.Contracts.v1.Options;
using Villsource.ObjectValue;

namespace Villsource.FSH.Modules.People.Features.v1.Options.Queries;

public sealed class GetWorkerTypeEnumOptionsQueryHandler
    : IRequestHandler<GetWorkerTypeEnumOptionsQuery, IReadOnlyList<UnifiedOptionItemDto>>
{
    public ValueTask<IReadOnlyList<UnifiedOptionItemDto>> Handle(GetWorkerTypeEnumOptionsQuery request, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(request);
        return ValueTask.FromResult(EnumOptionsProjection.FilterAndMap(WorkerType.Items, x => x.Key, x => x.DisplayName, x => x.SortOrder, request.Keyword));
    }
}

public sealed class GetEngagementCategoryEnumOptionsQueryHandler
    : IRequestHandler<GetEngagementCategoryEnumOptionsQuery, IReadOnlyList<UnifiedOptionItemDto>>
{
    public ValueTask<IReadOnlyList<UnifiedOptionItemDto>> Handle(GetEngagementCategoryEnumOptionsQuery request, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(request);
        return ValueTask.FromResult(EnumOptionsProjection.FilterAndMap(EngagementCategory.Items, x => x.Key, x => x.DisplayName, x => x.SortOrder, request.Keyword));
    }
}

public sealed class GetWorkRelationshipStatusEnumOptionsQueryHandler
    : IRequestHandler<GetWorkRelationshipStatusEnumOptionsQuery, IReadOnlyList<UnifiedOptionItemDto>>
{
    public ValueTask<IReadOnlyList<UnifiedOptionItemDto>> Handle(GetWorkRelationshipStatusEnumOptionsQuery request, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(request);
        return ValueTask.FromResult(EnumOptionsProjection.FilterAndMap(WorkRelationshipStatus.Items, x => x.Key, x => x.DisplayName, x => x.SortOrder, request.Keyword));
    }
}

public sealed class GetPositionAssignmentTypeEnumOptionsQueryHandler
    : IRequestHandler<GetPositionAssignmentTypeEnumOptionsQuery, IReadOnlyList<UnifiedOptionItemDto>>
{
    public ValueTask<IReadOnlyList<UnifiedOptionItemDto>> Handle(GetPositionAssignmentTypeEnumOptionsQuery request, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(request);
        return ValueTask.FromResult(EnumOptionsProjection.FilterAndMap(PositionAssignmentType.Items, x => x.Key, x => x.DisplayName, x => x.SortOrder, request.Keyword));
    }
}

public sealed class GetIdentificationTypeEnumOptionsQueryHandler
    : IRequestHandler<GetIdentificationTypeEnumOptionsQuery, IReadOnlyList<UnifiedOptionItemDto>>
{
    public ValueTask<IReadOnlyList<UnifiedOptionItemDto>> Handle(GetIdentificationTypeEnumOptionsQuery request, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(request);
        return ValueTask.FromResult(EnumOptionsProjection.FilterAndMap(IdentificationType.Items, x => x.Key, x => x.DisplayName, x => x.SortOrder, request.Keyword));
    }
}

public sealed class GetGenderEnumOptionsQueryHandler
    : IRequestHandler<GetGenderEnumOptionsQuery, IReadOnlyList<UnifiedOptionItemDto>>
{
    public ValueTask<IReadOnlyList<UnifiedOptionItemDto>> Handle(GetGenderEnumOptionsQuery request, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(request);
        return ValueTask.FromResult(EnumOptionsProjection.FilterAndMap(Gender.Items, x => x.Key, x => x.DisplayName, x => x.SortOrder, request.Keyword));
    }
}

public sealed class GetTerminationCategoryEnumOptionsQueryHandler
    : IRequestHandler<GetTerminationCategoryEnumOptionsQuery, IReadOnlyList<UnifiedOptionItemDto>>
{
    public ValueTask<IReadOnlyList<UnifiedOptionItemDto>> Handle(GetTerminationCategoryEnumOptionsQuery request, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(request);
        return ValueTask.FromResult(EnumOptionsProjection.FilterAndMap(TerminationCategory.Items, x => x.Key, x => x.DisplayName, x => x.SortOrder, request.Keyword));
    }
}

public sealed class GetWorkforceActionTypeEnumOptionsQueryHandler
    : IRequestHandler<GetWorkforceActionTypeEnumOptionsQuery, IReadOnlyList<UnifiedOptionItemDto>>
{
    public ValueTask<IReadOnlyList<UnifiedOptionItemDto>> Handle(GetWorkforceActionTypeEnumOptionsQuery request, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(request);
        return ValueTask.FromResult(EnumOptionsProjection.FilterAndMap(WorkforceActionType.Items, x => x.Key, x => x.DisplayName, x => x.SortOrder, request.Keyword));
    }
}

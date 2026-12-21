using FluentValidation;
using FSH.Framework.Persistence;
using FSH.Framework.Shared.Identity.Authorization;
using FSH.Framework.Shared.Persistence;
using Mediator;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using Microsoft.EntityFrameworkCore;
using Villsource.FSH.Modules.People.Contracts.Authorization;
using Villsource.FSH.Modules.People.Contracts.Constants;
using Villsource.FSH.Modules.People.Contracts.v1.Options;
using Villsource.FSH.Modules.People.Data;
using Villsource.FSH.Modules.People.Domain.Persons;
using Villsource.FSH.Modules.People.Domain.WorkRelationships;
using Villsource.ObjectValue;

namespace Villsource.FSH.Modules.People.Features.v1.Options;

// ── Validators for Paginated Lookup Option Queries ────────────────────────────

public sealed class GetPersonLookupOptionsQueryValidator : AbstractValidator<GetPersonLookupOptionsQuery>
{
    public GetPersonLookupOptionsQueryValidator()
    {
        RuleFor(x => x.PageNumber).GreaterThanOrEqualTo(1).When(x => x.PageNumber.HasValue);
        RuleFor(x => x.PageSize).InclusiveBetween(1, 200).When(x => x.PageSize.HasValue);
    }
}

public sealed class GetWorkerLookupOptionsQueryValidator : AbstractValidator<GetWorkerLookupOptionsQuery>
{
    public GetWorkerLookupOptionsQueryValidator()
    {
        RuleFor(x => x.PageNumber).GreaterThanOrEqualTo(1).When(x => x.PageNumber.HasValue);
        RuleFor(x => x.PageSize).InclusiveBetween(1, 200).When(x => x.PageSize.HasValue);
    }
}

// ── Enum Option Handlers ──────────────────────────────────────────────────────

internal static class EnumOptionsProjection
{
    public static IReadOnlyList<UnifiedOptionItemDto> FilterAndMap<TEnum>(
        IEnumerable<TEnum> items,
        Func<TEnum, string> getKey,
        Func<TEnum, string> getLabel,
        Func<TEnum, int> getOrder,
        string? keyword)
    {
        var query = items.OrderBy(getOrder);
        return query
            .Where(i =>
                string.IsNullOrWhiteSpace(keyword) ||
                getKey(i).Contains(keyword.Trim(), StringComparison.OrdinalIgnoreCase) ||
                getLabel(i).Contains(keyword.Trim(), StringComparison.OrdinalIgnoreCase))
            .Select(i => new UnifiedOptionItemDto(
                Value: getKey(i),
                Label: getLabel(i),
                Description: null,
                Disable: false,
                Metadata: new Dictionary<string, object>(StringComparer.Ordinal)
                {
                    ["sortOrder"] = getOrder(i)
                }))
            .ToList();
    }
}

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

// ── Lookup Option Handlers ────────────────────────────────────────────────────

public sealed record PersonLookupRow(
    string ReferenceId,
    string InternationalLabel,
    string PrimaryWorkEmail,
    bool IsActive,
    string LocalName,
    string? UserId);

public sealed class PersonLookupOptionsSpec : Specification<Person, PersonLookupRow>
{
    public PersonLookupOptionsSpec(GetPersonLookupOptionsQuery request)
    {
        ArgumentNullException.ThrowIfNull(request);

        if (request.IsActive.HasValue)
        {
            Where(p => p.IsActive == request.IsActive.Value);
        }

        if (!string.IsNullOrWhiteSpace(request.Keyword))
        {
            var kw = request.Keyword.Trim();
            Where(p =>
                EF.Functions.ILike(p.FirstName, $"%{kw}%") ||
                EF.Functions.ILike(p.LastName, $"%{kw}%") ||
                EF.Functions.ILike(p.InternationalFirstName, $"%{kw}%") ||
                EF.Functions.ILike(p.InternationalLastName, $"%{kw}%") ||
                EF.Functions.ILike(p.PrimaryWorkEmail, $"%{kw}%"));
        }

        OrderBy(p => p.InternationalFirstName);

        Select(p => new PersonLookupRow(
            p.ReferenceId,
            p.InternationalTitle + " " + p.InternationalFirstName + " " + p.InternationalLastName,
            p.PrimaryWorkEmail,
            p.IsActive,
            p.Title + " " + p.FirstName + " " + p.LastName,
            p.UserId));
    }
}

public sealed class GetPersonLookupOptionsQueryHandler(PeopleDbContext dbContext)
    : IRequestHandler<GetPersonLookupOptionsQuery, PagedResponse<UnifiedOptionItemDto>>
{
    public async ValueTask<PagedResponse<UnifiedOptionItemDto>> Handle(
        GetPersonLookupOptionsQuery request,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(request);

        var rawPage = await dbContext.Persons
            .ApplySpecification(new PersonLookupOptionsSpec(request))
            .ToPagedResponseAsync(request, cancellationToken)
            .ConfigureAwait(false);

        var mapped = rawPage.Items
            .Select(r => new UnifiedOptionItemDto(
                Value: r.ReferenceId,
                Label: r.InternationalLabel,
                Description: r.PrimaryWorkEmail,
                Disable: !r.IsActive,
                Metadata: new Dictionary<string, object>(StringComparer.Ordinal)
                {
                    ["localName"] = r.LocalName,
                    ["userId"] = r.UserId ?? string.Empty
                }))
            .ToList();

        return new PagedResponse<UnifiedOptionItemDto>
        {
            Items = mapped,
            PageNumber = rawPage.PageNumber,
            PageSize = rawPage.PageSize,
            TotalCount = rawPage.TotalCount,
            TotalPages = rawPage.TotalPages
        };
    }
}

public sealed record WorkerLookupRow(
    string ReferenceId,
    string Label,
    string WorkerType,
    bool IsActive,
    string PersonRefId,
    string LegalEntityRefId,
    string CurrentStatus);

public sealed class WorkerLookupOptionsSpec : Specification<WorkRelationship, WorkerLookupRow>
{
    public WorkerLookupOptionsSpec(GetWorkerLookupOptionsQuery request)
    {
        ArgumentNullException.ThrowIfNull(request);

        if (request.IsActive.HasValue)
        {
            Where(w => w.IsActive == request.IsActive.Value);
        }

        if (!string.IsNullOrWhiteSpace(request.LegalEntityRefId))
        {
            var leRef = request.LegalEntityRefId.Trim();
            Where(w => w.LegalEntityRefId == leRef);
        }

        if (!string.IsNullOrWhiteSpace(request.WorkerType))
        {
            var wt = WorkerType.FromKey(request.WorkerType).Key;
            Where(w => w.WorkerType == wt);
        }

        if (!string.IsNullOrWhiteSpace(request.OrgUnitRefId))
        {
            var ouRef = request.OrgUnitRefId.Trim();
            var now = DateTimeOffset.UtcNow;
            Where(w => w.PositionAssignments.Any(a =>
                a.OrgUnitRefId == ouRef &&
                a.EffectiveFrom <= now &&
                (!a.EffectiveTo.HasValue || a.EffectiveTo.Value > now)));
        }

        if (!string.IsNullOrWhiteSpace(request.Keyword))
        {
            var kw = request.Keyword.Trim();
            Where(w =>
                EF.Functions.ILike(w.WorkerCode, $"%{kw}%") ||
                (w.Person != null && (
                    EF.Functions.ILike(w.Person.InternationalFirstName, $"%{kw}%") ||
                    EF.Functions.ILike(w.Person.InternationalLastName, $"%{kw}%") ||
                    EF.Functions.ILike(w.Person.FirstName, $"%{kw}%") ||
                    EF.Functions.ILike(w.Person.LastName, $"%{kw}%"))));
        }

        OrderBy(w => w.WorkerCode);

        Select(w => new WorkerLookupRow(
            w.ReferenceId,
            w.WorkerCode + " - " + (w.Person != null ? w.Person.InternationalFirstName + " " + w.Person.InternationalLastName : string.Empty),
            w.WorkerType,
            w.IsActive,
            w.Person != null ? w.Person.ReferenceId : string.Empty,
            w.LegalEntityRefId,
            w.CurrentStatus));
    }
}

public sealed class GetWorkerLookupOptionsQueryHandler(PeopleDbContext dbContext)
    : IRequestHandler<GetWorkerLookupOptionsQuery, PagedResponse<UnifiedOptionItemDto>>
{
    public async ValueTask<PagedResponse<UnifiedOptionItemDto>> Handle(
        GetWorkerLookupOptionsQuery request,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(request);

        var rawPage = await dbContext.WorkRelationships
            .ApplySpecification(new WorkerLookupOptionsSpec(request))
            .ToPagedResponseAsync(request, cancellationToken)
            .ConfigureAwait(false);

        var mapped = rawPage.Items
            .Select(r => new UnifiedOptionItemDto(
                Value: r.ReferenceId,
                Label: r.Label,
                Description: r.WorkerType,
                Disable: !r.IsActive,
                Metadata: new Dictionary<string, object>(StringComparer.Ordinal)
                {
                    ["personRefId"] = r.PersonRefId,
                    ["legalEntityRefId"] = r.LegalEntityRefId,
                    ["status"] = r.CurrentStatus
                }))
            .ToList();

        return new PagedResponse<UnifiedOptionItemDto>
        {
            Items = mapped,
            PageNumber = rawPage.PageNumber,
            PageSize = rawPage.PageSize,
            TotalCount = rawPage.TotalCount,
            TotalPages = rawPage.TotalPages
        };
    }
}

// ── Endpoints ─────────────────────────────────────────────────────────────────

public static class PeopleOptionEndpoints
{
    public static IEndpointRouteBuilder MapPeopleOptionEndpoints(this IEndpointRouteBuilder app)
    {
        var enums = app.MapGroup("/enum").RequireAuthorization();

        enums.MapGet("/worker-types", async (string? keyword, ISender m, CancellationToken ct) =>
                Results.Ok(await m.Send(new GetWorkerTypeEnumOptionsQuery(keyword), ct).ConfigureAwait(false)))
            .WithName("GetPeopleWorkerTypeEnumOptions");

        enums.MapGet("/engagement-categories", async (string? keyword, ISender m, CancellationToken ct) =>
                Results.Ok(await m.Send(new GetEngagementCategoryEnumOptionsQuery(keyword), ct).ConfigureAwait(false)))
            .WithName("GetPeopleEngagementCategoryEnumOptions");

        enums.MapGet("/work-relationship-statuses", async (string? keyword, ISender m, CancellationToken ct) =>
                Results.Ok(await m.Send(new GetWorkRelationshipStatusEnumOptionsQuery(keyword), ct).ConfigureAwait(false)))
            .WithName("GetPeopleWorkRelationshipStatusEnumOptions");

        enums.MapGet("/position-assignment-types", async (string? keyword, ISender m, CancellationToken ct) =>
                Results.Ok(await m.Send(new GetPositionAssignmentTypeEnumOptionsQuery(keyword), ct).ConfigureAwait(false)))
            .WithName("GetPeoplePositionAssignmentTypeEnumOptions");

        enums.MapGet("/identification-types", async (string? keyword, ISender m, CancellationToken ct) =>
                Results.Ok(await m.Send(new GetIdentificationTypeEnumOptionsQuery(keyword), ct).ConfigureAwait(false)))
            .WithName("GetPeopleIdentificationTypeEnumOptions");

        enums.MapGet("/genders", async (string? keyword, ISender m, CancellationToken ct) =>
                Results.Ok(await m.Send(new GetGenderEnumOptionsQuery(keyword), ct).ConfigureAwait(false)))
            .WithName("GetPeopleGenderEnumOptions");

        enums.MapGet("/termination-categories", async (string? keyword, ISender m, CancellationToken ct) =>
                Results.Ok(await m.Send(new GetTerminationCategoryEnumOptionsQuery(keyword), ct).ConfigureAwait(false)))
            .WithName("GetPeopleTerminationCategoryEnumOptions");

        enums.MapGet("/workforce-action-types", async (string? keyword, ISender m, CancellationToken ct) =>
                Results.Ok(await m.Send(new GetWorkforceActionTypeEnumOptionsQuery(keyword), ct).ConfigureAwait(false)))
            .WithName("GetPeopleWorkforceActionTypeEnumOptions");

        var lookups = app.MapGroup("/lookup").RequireAuthorization();

        lookups.MapGet("/persons", async ([AsParameters] GetPersonLookupOptionsQuery q, ISender m, CancellationToken ct) =>
                Results.Ok(await m.Send(q, ct).ConfigureAwait(false)))
            .RequirePermission(PeoplePermissions.Persons.View)
            .WithName("GetPeoplePersonLookupOptions");

        lookups.MapGet("/workers", async ([AsParameters] GetWorkerLookupOptionsQuery q, ISender m, CancellationToken ct) =>
                Results.Ok(await m.Send(q, ct).ConfigureAwait(false)))
            .RequirePermission(PeoplePermissions.WorkRelationships.View)
            .WithName("GetPeopleWorkerLookupOptions");

        return app;
    }
}

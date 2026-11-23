using FluentValidation;
using FSH.Framework.Core.Context;
using FSH.Framework.Core.Exceptions;
using FSH.Framework.Persistence;
using FSH.Framework.Shared.Persistence;
using Mediator;
using Microsoft.EntityFrameworkCore;
using Villsource.FSH.Modules.Employees.Contracts.v1.Employees.Dtos;
using Villsource.FSH.Modules.Employees.Contracts.v1.Employees.Queries;
using Villsource.FSH.Modules.Employees.Data;
using Villsource.FSH.Modules.Employees.Domain.Employees;
using Villsource.FSH.Modules.Employees.Features.v1.Employees.Mappers;
using Villsource.FSH.Modules.Employees.Features.v1.Employees.Specifications;
using Villsource.Tool.UniqueKey;

namespace Villsource.FSH.Modules.Employees.Features.v1.Employees.Queries;

public sealed class SearchEmployeesQueryHandler(EmployeesDbContext dbContext)
    : IQueryHandler<SearchEmployeesQuery, PagedResponse<EmployeeSummaryDto>>
{
    public async ValueTask<PagedResponse<EmployeeSummaryDto>> Handle(
        SearchEmployeesQuery request,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(request);

        return await dbContext.Employees
            .ApplySpecification(new SearchEmployeesSpec(request))
            .ToPagedResponseAsync(request, cancellationToken)
            .ConfigureAwait(false);
    }
}

public sealed class SearchEmployeesQueryValidator : AbstractValidator<SearchEmployeesQuery>
{
    public SearchEmployeesQueryValidator()
    {
        RuleFor(x => x.PageNumber).GreaterThanOrEqualTo(1).When(x => x.PageNumber.HasValue);
        RuleFor(x => x.PageSize).InclusiveBetween(1, 100).When(x => x.PageSize.HasValue);
        RuleFor(x => x.LegalEntityRefId).MaximumLength(VillsourceId.KeySizes)
            .When(x => !string.IsNullOrWhiteSpace(x.LegalEntityRefId));
        RuleFor(x => x.OrgUnitRefId).MaximumLength(VillsourceId.KeySizes)
            .When(x => !string.IsNullOrWhiteSpace(x.OrgUnitRefId));
        RuleFor(x => x.PositionRefId).MaximumLength(VillsourceId.KeySizes)
            .When(x => !string.IsNullOrWhiteSpace(x.PositionRefId));
    }
}

public sealed class GetEmployeeLookupsQueryHandler(EmployeesDbContext dbContext)
    : IQueryHandler<GetEmployeeLookupsQuery, IReadOnlyList<EmployeeLookupDto>>
{
    public async ValueTask<IReadOnlyList<EmployeeLookupDto>> Handle(
        GetEmployeeLookupsQuery request,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(request);

        var query = dbContext.Employees.AsNoTracking();

        if (!string.IsNullOrWhiteSpace(request.LegalEntityRefId))
        {
            var leRef = request.LegalEntityRefId.Trim();
            query = query.Where(e => e.LegalEntityRefId == leRef);
        }

        if (!string.IsNullOrWhiteSpace(request.OrgUnitRefId))
        {
            var ouRef = request.OrgUnitRefId.Trim();
            query = query.Where(e => e.Employments.Any(a => !a.IsDeleted && a.IsActive && a.OrgUnitRefId == ouRef));
        }

        if (request.ActiveOnly)
        {
            query = query.Where(e => e.IsActive);
        }

        if (!string.IsNullOrWhiteSpace(request.Keyword))
        {
            var keyword = request.Keyword.Trim();
            query = query.Where(e =>
                EF.Functions.ILike(e.EmployeeCode, $"%{keyword}%") ||
                EF.Functions.ILike(e.FirstName, $"%{keyword}%") ||
                EF.Functions.ILike(e.LastName, $"%{keyword}%") ||
                EF.Functions.ILike(e.InternationalFirstName, $"%{keyword}%") ||
                EF.Functions.ILike(e.InternationalLastName, $"%{keyword}%") ||
                (e.Nickname != null && EF.Functions.ILike(e.Nickname, $"%{keyword}%")) ||
                EF.Functions.ILike(e.WorkEmail, $"%{keyword}%"));
        }

        return await query
            .OrderBy(e => e.EmployeeCode)
            .Select(e => new
            {
                e.ReferenceId,
                e.LegalEntityRefId,
                e.EmployeeCode,
                e.UserId,
                e.FirstName,
                e.LastName,
                e.InternationalFirstName,
                e.InternationalLastName,
                e.Nickname,
                e.WorkEmail,
                e.AvatarUrl,
                e.Status,
                e.IsActive,
                Primary = e.Employments
                    .Where(a => !a.IsDeleted && a.IsActive && a.IsPrimary)
                    .OrderByDescending(a => a.EffectiveFrom)
                    .Select(a => new { a.PositionRefId, a.PositionTitle, a.OrgUnitRefId })
                    .FirstOrDefault()
            })
            .Select(e => new EmployeeLookupDto(
                e.ReferenceId,
                e.LegalEntityRefId,
                e.EmployeeCode,
                e.UserId,
                e.FirstName,
                e.LastName,
                e.InternationalFirstName,
                e.InternationalLastName,
                e.Nickname,
                e.WorkEmail,
                e.AvatarUrl,
                e.Primary != null ? e.Primary.PositionRefId : null,
                e.Primary != null ? e.Primary.PositionTitle : null,
                e.Primary != null ? e.Primary.OrgUnitRefId : null,
                e.Status,
                e.IsActive))
            .ToListAsync(cancellationToken)
            .ConfigureAwait(false);
    }
}

public sealed class GetEmployeeLookupsQueryValidator : AbstractValidator<GetEmployeeLookupsQuery>
{
    public GetEmployeeLookupsQueryValidator()
    {
        RuleFor(x => x.LegalEntityRefId).MaximumLength(VillsourceId.KeySizes)
            .When(x => !string.IsNullOrWhiteSpace(x.LegalEntityRefId));
        RuleFor(x => x.OrgUnitRefId).MaximumLength(VillsourceId.KeySizes)
            .When(x => !string.IsNullOrWhiteSpace(x.OrgUnitRefId));
    }
}

public sealed class GetEmployeeByRefIdQueryHandler(EmployeesDbContext dbContext)
    : IQueryHandler<GetEmployeeByRefIdQuery, EmployeeDetailDto>
{
    public async ValueTask<EmployeeDetailDto> Handle(
        GetEmployeeByRefIdQuery request,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(request);

        var entity = await dbContext.Employees
                         .AsNoTracking()
                         .ApplySpecification(new GetEmployeeByRefIdSpec(request.RefId))
                         .AsSplitQuery()
                         .FirstOrDefaultAsync(cancellationToken)
                         .ConfigureAwait(false)
                     ?? throw new NotFoundException($"Employee '{request.RefId}' was not found.");

        return entity.ToDetailDto();
    }
}

public sealed class GetEmployeeByRefIdQueryValidator : AbstractValidator<GetEmployeeByRefIdQuery>
{
    public GetEmployeeByRefIdQueryValidator() =>
        RuleFor(x => x.RefId).NotEmpty().MaximumLength(VillsourceId.KeySizes);
}

public sealed class GetEmployeeByUserIdQueryHandler(EmployeesDbContext dbContext)
    : IQueryHandler<GetEmployeeByUserIdQuery, EmployeeDetailDto>
{
    public async ValueTask<EmployeeDetailDto> Handle(
        GetEmployeeByUserIdQuery request,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(request);

        var normalizedUserId = request.UserId.Trim();
        var entity = await dbContext.Employees
                         .AsNoTracking()
                         .ApplySpecification(new GetEmployeeByUserIdSpec(normalizedUserId))
                         .AsSplitQuery()
                         .FirstOrDefaultAsync(cancellationToken)
                         .ConfigureAwait(false)
                     ?? throw new NotFoundException($"No employee is linked to user '{normalizedUserId}'.");

        return entity.ToDetailDto();
    }
}

public sealed class GetEmployeeByUserIdQueryValidator : AbstractValidator<GetEmployeeByUserIdQuery>
{
    public GetEmployeeByUserIdQueryValidator() =>
        RuleFor(x => x.UserId).NotEmpty().MaximumLength(EmployeeRules.MaxUserIdLength);
}

public sealed class GetMyEmployeeProfileQueryHandler(EmployeesDbContext dbContext, ICurrentUser currentUser)
    : IQueryHandler<GetMyEmployeeProfileQuery, EmployeeDetailDto>
{
    public async ValueTask<EmployeeDetailDto> Handle(
        GetMyEmployeeProfileQuery request,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(request);

        var userGuid = currentUser.GetUserId();
        if (userGuid == Guid.Empty)
        {
            throw new NotFoundException("Current user is not authenticated or has no user ID.");
        }

        var userId = userGuid.ToString();
        var entity = await dbContext.Employees
                         .AsNoTracking()
                         .ApplySpecification(new GetEmployeeByUserIdSpec(userId))
                         .AsSplitQuery()
                         .FirstOrDefaultAsync(cancellationToken)
                         .ConfigureAwait(false)
                     ?? throw new NotFoundException($"No employee profile is linked to user '{userId}'.");

        return entity.ToDetailDto();
    }
}

public sealed class GetMyEmployeeProfileQueryValidator : AbstractValidator<GetMyEmployeeProfileQuery>;

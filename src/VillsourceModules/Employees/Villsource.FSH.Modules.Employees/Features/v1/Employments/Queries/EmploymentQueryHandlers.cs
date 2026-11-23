using FluentValidation;
using FSH.Framework.Core.Exceptions;
using FSH.Framework.Persistence;
using FSH.Framework.Shared.Persistence;
using Mediator;
using Microsoft.EntityFrameworkCore;
using Villsource.FSH.Modules.Employees.Contracts.Services;
using Villsource.FSH.Modules.Employees.Contracts.Services.Dtos;
using Villsource.FSH.Modules.Employees.Contracts.v1.Employments.Dtos;
using Villsource.FSH.Modules.Employees.Contracts.v1.Employments.Queries;
using Villsource.FSH.Modules.Employees.Data;
using Villsource.FSH.Modules.Employees.Features.v1.Employments.Mappers;
using Villsource.FSH.Modules.Employees.Features.v1.Employments.Specifications;
using Villsource.Tool.UniqueKey;

namespace Villsource.FSH.Modules.Employees.Features.v1.Employments.Queries;

public sealed class SearchEmploymentsQueryHandler(EmployeesDbContext dbContext)
    : IQueryHandler<SearchEmploymentsQuery, PagedResponse<EmploymentSummaryDto>>
{
    public async ValueTask<PagedResponse<EmploymentSummaryDto>> Handle(
        SearchEmploymentsQuery request,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(request);

        return await dbContext.Employments
            .ApplySpecification(new SearchEmploymentsSpec(request))
            .ToPagedResponseAsync(request, cancellationToken)
            .ConfigureAwait(false);
    }
}

public sealed class SearchEmploymentsQueryValidator : AbstractValidator<SearchEmploymentsQuery>
{
    public SearchEmploymentsQueryValidator()
    {
        RuleFor(x => x.PageNumber).GreaterThanOrEqualTo(1).When(x => x.PageNumber.HasValue);
        RuleFor(x => x.PageSize).InclusiveBetween(1, 100).When(x => x.PageSize.HasValue);
        RuleFor(x => x.EmployeeRefId).MaximumLength(VillsourceId.KeySizes)
            .When(x => !string.IsNullOrWhiteSpace(x.EmployeeRefId));
        RuleFor(x => x.PositionRefId).MaximumLength(VillsourceId.KeySizes)
            .When(x => !string.IsNullOrWhiteSpace(x.PositionRefId));
        RuleFor(x => x.LegalEntityRefId).MaximumLength(VillsourceId.KeySizes)
            .When(x => !string.IsNullOrWhiteSpace(x.LegalEntityRefId));
        RuleFor(x => x.OrgUnitRefId).MaximumLength(VillsourceId.KeySizes)
            .When(x => !string.IsNullOrWhiteSpace(x.OrgUnitRefId));
    }
}

public sealed class GetEmploymentByRefIdQueryHandler(EmployeesDbContext dbContext)
    : IQueryHandler<GetEmploymentByRefIdQuery, EmploymentDetailDto>
{
    public async ValueTask<EmploymentDetailDto> Handle(
        GetEmploymentByRefIdQuery request,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(request);

        var entity = await dbContext.Employments
                         .AsNoTracking()
                         .ApplySpecification(new GetEmploymentByRefIdSpec(request.RefId))
                         .AsSplitQuery()
                         .FirstOrDefaultAsync(cancellationToken)
                         .ConfigureAwait(false)
                     ?? throw new NotFoundException($"Employment '{request.RefId}' was not found.");

        return entity.ToDetailDto();
    }
}

public sealed class GetEmploymentByRefIdQueryValidator : AbstractValidator<GetEmploymentByRefIdQuery>
{
    public GetEmploymentByRefIdQueryValidator() =>
        RuleFor(x => x.RefId).NotEmpty().MaximumLength(VillsourceId.KeySizes);
}

public sealed class GetEmployeeEmploymentsQueryHandler(EmployeesDbContext dbContext)
    : IQueryHandler<GetEmployeeEmploymentsQuery, IReadOnlyList<EmploymentSummaryDto>>
{
    public async ValueTask<IReadOnlyList<EmploymentSummaryDto>> Handle(
        GetEmployeeEmploymentsQuery request,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(request);

        var empRef = request.EmployeeRefId.Trim();
        var employeeExists = await dbContext.Employees
            .AsNoTracking()
            .AnyAsync(e => e.ReferenceId == empRef, cancellationToken)
            .ConfigureAwait(false);

        if (!employeeExists)
        {
            throw new NotFoundException($"Employee '{empRef}' was not found.");
        }

        var query = dbContext.Employments
            .AsNoTracking()
            .Where(a => a.Employee != null && a.Employee.ReferenceId == empRef);

        if (request.ActiveOnly)
        {
            query = query.Where(a => a.IsActive);
        }

        return await query
            .OrderByDescending(a => a.IsActive)
            .ThenByDescending(a => a.IsPrimary)
            .ThenByDescending(a => a.EffectiveFrom)
            .Select(a => new EmploymentSummaryDto(
                a.ReferenceId,
                a.Employee!.ReferenceId,
                a.Employee.EmployeeCode,
                a.Employee.MiddleName != null
                    ? a.Employee.Title + " " + a.Employee.FirstName + " " + a.Employee.MiddleName + " " + a.Employee.LastName
                    : a.Employee.Title + " " + a.Employee.FirstName + " " + a.Employee.LastName,
                a.Employee.InternationalMiddleName != null
                    ? a.Employee.InternationalTitle + " " + a.Employee.InternationalFirstName + " " + a.Employee.InternationalMiddleName + " " + a.Employee.InternationalLastName
                    : a.Employee.InternationalTitle + " " + a.Employee.InternationalFirstName + " " + a.Employee.InternationalLastName,
                a.Employee.UserId,
                a.PositionRefId,
                a.PositionCode,
                a.PositionTitle,
                a.LegalEntityRefId,
                a.OrgUnitRefId,
                a.AssignmentType,
                a.IsPrimary,
                a.FtePercentage,
                a.EffectiveFrom,
                a.EffectiveTo,
                a.IsActive,
                a.Contracts
                    .Where(c => !c.IsDeleted && c.IsActive)
                    .OrderByDescending(c => c.StartDate)
                    .Select(c => c.ReferenceId)
                    .FirstOrDefault(),
                a.Contracts
                    .Where(c => !c.IsDeleted && c.IsActive)
                    .OrderByDescending(c => c.StartDate)
                    .Select(c => c.ContractNumber)
                    .FirstOrDefault()))
            .ToListAsync(cancellationToken)
            .ConfigureAwait(false);
    }
}

public sealed class GetEmployeeEmploymentsQueryValidator : AbstractValidator<GetEmployeeEmploymentsQuery>
{
    public GetEmployeeEmploymentsQueryValidator() =>
        RuleFor(x => x.EmployeeRefId).NotEmpty().MaximumLength(VillsourceId.KeySizes);
}

public sealed class GetPositionIncumbentsQueryHandler(IEmployeeDirectoryService directoryService)
    : IQueryHandler<GetPositionIncumbentsQuery, IReadOnlyList<PositionIncumbentDto>>
{
    public async ValueTask<IReadOnlyList<PositionIncumbentDto>> Handle(
        GetPositionIncumbentsQuery request,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(request);

        return await directoryService
            .GetPositionIncumbentsAsync(
                request.PositionRefId,
                request.IncludeActing,
                request.AsOfUtc,
                cancellationToken)
            .ConfigureAwait(false);
    }
}

public sealed class GetPositionIncumbentsQueryValidator : AbstractValidator<GetPositionIncumbentsQuery>
{
    public GetPositionIncumbentsQueryValidator() =>
        RuleFor(x => x.PositionRefId).NotEmpty().MaximumLength(VillsourceId.KeySizes);
}

using FluentValidation;
using FSH.Framework.Core.Exceptions;
using FSH.Framework.Persistence;
using FSH.Framework.Shared.Persistence;
using Mediator;
using Microsoft.EntityFrameworkCore;
using Villsource.FSH.Modules.Employees.Contracts.v1.Contracts.Dtos;
using Villsource.FSH.Modules.Employees.Contracts.v1.Contracts.Queries;
using Villsource.FSH.Modules.Employees.Data;
using Villsource.FSH.Modules.Employees.Features.v1.Contracts.Mappers;
using Villsource.FSH.Modules.Employees.Features.v1.Contracts.Specifications;
using Villsource.Tool.UniqueKey;

namespace Villsource.FSH.Modules.Employees.Features.v1.Contracts.Queries;

public sealed class SearchContractsQueryHandler(EmployeesDbContext dbContext)
    : IQueryHandler<SearchContractsQuery, PagedResponse<ContractSummaryDto>>
{
    public async ValueTask<PagedResponse<ContractSummaryDto>> Handle(
        SearchContractsQuery request,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(request);

        return await dbContext.Contracts
            .ApplySpecification(new SearchContractsSpec(request))
            .ToPagedResponseAsync(request, cancellationToken)
            .ConfigureAwait(false);
    }
}

public sealed class SearchContractsQueryValidator : AbstractValidator<SearchContractsQuery>
{
    public SearchContractsQueryValidator()
    {
        RuleFor(x => x.PageNumber).GreaterThanOrEqualTo(1).When(x => x.PageNumber.HasValue);
        RuleFor(x => x.PageSize).InclusiveBetween(1, 100).When(x => x.PageSize.HasValue);
        RuleFor(x => x.EmployeeRefId).MaximumLength(VillsourceId.KeySizes)
            .When(x => !string.IsNullOrWhiteSpace(x.EmployeeRefId));
        RuleFor(x => x.EmploymentRefId).MaximumLength(VillsourceId.KeySizes)
            .When(x => !string.IsNullOrWhiteSpace(x.EmploymentRefId));
        RuleFor(x => x.LegalEntityRefId).MaximumLength(VillsourceId.KeySizes)
            .When(x => !string.IsNullOrWhiteSpace(x.LegalEntityRefId));
    }
}

public sealed class GetContractByRefIdQueryHandler(EmployeesDbContext dbContext)
    : IQueryHandler<GetContractByRefIdQuery, ContractDetailDto>
{
    public async ValueTask<ContractDetailDto> Handle(
        GetContractByRefIdQuery request,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(request);

        var entity = await dbContext.Contracts
                         .AsNoTracking()
                         .ApplySpecification(new GetContractByRefIdSpec(request.RefId))
                         .AsSplitQuery()
                         .FirstOrDefaultAsync(cancellationToken)
                         .ConfigureAwait(false)
                     ?? throw new NotFoundException($"Employment contract '{request.RefId}' was not found.");

        return entity.ToDetailDto();
    }
}

public sealed class GetContractByRefIdQueryValidator : AbstractValidator<GetContractByRefIdQuery>
{
    public GetContractByRefIdQueryValidator() =>
        RuleFor(x => x.RefId).NotEmpty().MaximumLength(VillsourceId.KeySizes);
}

public sealed class GetEmployeeContractsQueryHandler(EmployeesDbContext dbContext)
    : IQueryHandler<GetEmployeeContractsQuery, IReadOnlyList<ContractSummaryDto>>
{
    public async ValueTask<IReadOnlyList<ContractSummaryDto>> Handle(
        GetEmployeeContractsQuery request,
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

        var query = dbContext.Contracts
            .AsNoTracking()
            .Where(c => c.Employee != null && c.Employee.ReferenceId == empRef);

        if (request.ActiveOnly)
        {
            query = query.Where(c => c.IsActive);
        }

        return await query
            .OrderByDescending(c => c.IsActive)
            .ThenByDescending(c => c.StartDate)
            .Select(c => new ContractSummaryDto(
                c.ReferenceId,
                c.Employee!.ReferenceId,
                c.Employee.EmployeeCode,
                c.Employee.MiddleName != null
                    ? c.Employee.Title + " " + c.Employee.FirstName + " " + c.Employee.MiddleName + " " + c.Employee.LastName
                    : c.Employee.Title + " " + c.Employee.FirstName + " " + c.Employee.LastName,
                c.Employment != null ? c.Employment.ReferenceId : null,
                c.Employment != null ? c.Employment.PositionCode : null,
                c.Employment != null ? c.Employment.PositionTitle : null,
                c.LegalEntityRefId,
                c.ContractNumber,
                c.ContractType,
                c.Status,
                c.StartDate,
                c.EndDate,
                c.SignedDate,
                c.ProbationDays,
                c.NoticePeriodDays,
                c.BaseSalary,
                c.Currency,
                c.PayFrequency,
                c.IsActive))
            .ToListAsync(cancellationToken)
            .ConfigureAwait(false);
    }
}

public sealed class GetEmployeeContractsQueryValidator : AbstractValidator<GetEmployeeContractsQuery>
{
    public GetEmployeeContractsQueryValidator() =>
        RuleFor(x => x.EmployeeRefId).NotEmpty().MaximumLength(VillsourceId.KeySizes);
}

public sealed class GetEmploymentContractsQueryHandler(EmployeesDbContext dbContext)
    : IQueryHandler<GetEmploymentContractsQuery, IReadOnlyList<ContractSummaryDto>>
{
    public async ValueTask<IReadOnlyList<ContractSummaryDto>> Handle(
        GetEmploymentContractsQuery request,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(request);

        var employmentRef = request.EmploymentRefId.Trim();
        var employmentExists = await dbContext.Employments
            .AsNoTracking()
            .AnyAsync(a => a.ReferenceId == employmentRef, cancellationToken)
            .ConfigureAwait(false);

        if (!employmentExists)
        {
            throw new NotFoundException($"Employment '{employmentRef}' was not found.");
        }

        var query = dbContext.Contracts
            .AsNoTracking()
            .Where(c => c.Employment != null && c.Employment.ReferenceId == employmentRef);

        if (request.ActiveOnly)
        {
            query = query.Where(c => c.IsActive);
        }

        return await query
            .OrderByDescending(c => c.IsActive)
            .ThenByDescending(c => c.StartDate)
            .Select(c => new ContractSummaryDto(
                c.ReferenceId,
                c.Employee!.ReferenceId,
                c.Employee.EmployeeCode,
                c.Employee.MiddleName != null
                    ? c.Employee.Title + " " + c.Employee.FirstName + " " + c.Employee.MiddleName + " " + c.Employee.LastName
                    : c.Employee.Title + " " + c.Employee.FirstName + " " + c.Employee.LastName,
                c.Employment!.ReferenceId,
                c.Employment.PositionCode,
                c.Employment.PositionTitle,
                c.LegalEntityRefId,
                c.ContractNumber,
                c.ContractType,
                c.Status,
                c.StartDate,
                c.EndDate,
                c.SignedDate,
                c.ProbationDays,
                c.NoticePeriodDays,
                c.BaseSalary,
                c.Currency,
                c.PayFrequency,
                c.IsActive))
            .ToListAsync(cancellationToken)
            .ConfigureAwait(false);
    }
}

public sealed class GetEmploymentContractsQueryValidator : AbstractValidator<GetEmploymentContractsQuery>
{
    public GetEmploymentContractsQueryValidator() =>
        RuleFor(x => x.EmploymentRefId).NotEmpty().MaximumLength(VillsourceId.KeySizes);
}

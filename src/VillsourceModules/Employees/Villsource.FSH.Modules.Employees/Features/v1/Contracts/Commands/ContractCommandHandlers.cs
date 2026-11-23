using FluentValidation;
using FSH.Framework.Core.Context;
using FSH.Framework.Core.Exceptions;
using Mediator;
using Microsoft.EntityFrameworkCore;
using Villsource.FSH.Exceptions;
using Villsource.FSH.Modules.Employees.Contracts.Constants;
using Villsource.FSH.Modules.Employees.Contracts.v1.Contracts.Commands;
using Villsource.FSH.Modules.Employees.Data;
using Villsource.FSH.Modules.Employees.Domain.Contracts;
using Villsource.FSH.Modules.Employees.Domain.Employees;
using Villsource.Tool.UniqueKey;

namespace Villsource.FSH.Modules.Employees.Features.v1.Contracts.Commands;

public sealed class CreateContractCommandHandler(EmployeesDbContext dbContext)
    : ICommandHandler<CreateContractCommand, string>
{
    public async ValueTask<string> Handle(CreateContractCommand request, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(request);

        var empRefId = request.EmployeeRefId.Trim();
        var employee = await dbContext.Employees
                           .AsNoTracking()
                           .Where(e => e.ReferenceId == empRefId)
                           .Select(e => new { e.Id, e.ReferenceId, e.LegalEntityRefId, e.Status })
                           .FirstOrDefaultAsync(cancellationToken)
                           .ConfigureAwait(false)
                       ?? throw new NotFoundException($"Employee '{empRefId}' was not found.");

        if (employee.Status == EmployeeStatus.Terminated.Key)
        {
            throw new ConflictException($"Cannot create a contract for terminated employee '{empRefId}'.");
        }

        var normalizedNumber = ContractRules.NormalizeAndValidateContractNumber(request.ContractNumber);
        var duplicateNumber = await dbContext.Contracts
            .AsNoTracking()
            .AnyAsync(
                c => c.LegalEntityRefId == employee.LegalEntityRefId && c.ContractNumber == normalizedNumber,
                cancellationToken)
            .ConfigureAwait(false);

        if (duplicateNumber)
        {
            throw new ConflictException(
                $"Contract number '{normalizedNumber}' already exists in legal entity '{employee.LegalEntityRefId}'.");
        }

        Guid? employmentId = null;
        if (!string.IsNullOrWhiteSpace(request.EmploymentRefId))
        {
            var employmentRefId = request.EmploymentRefId.Trim();
            var employment = await dbContext.Employments
                                 .AsNoTracking()
                                 .Where(a => a.ReferenceId == employmentRefId)
                                 .Select(a => new { a.Id, a.EmployeeId })
                                 .FirstOrDefaultAsync(cancellationToken)
                                 .ConfigureAwait(false)
                             ?? throw new NotFoundException($"Employment '{employmentRefId}' was not found.");

            if (employment.EmployeeId != employee.Id)
            {
                throw new ConflictException(
                    $"Employment '{employmentRefId}' does not belong to employee '{empRefId}'.");
            }

            employmentId = employment.Id;
        }

        var contract = EmploymentContract.Create(
            employeeId: employee.Id,
            employeeRefId: employee.ReferenceId,
            legalEntityRefId: employee.LegalEntityRefId,
            contractNumber: normalizedNumber,
            contractType: request.ContractType,
            startDate: request.StartDate,
            employmentId: employmentId,
            endDate: request.EndDate,
            signedDate: request.SignedDate,
            probationDays: request.ProbationDays,
            noticePeriodDays: request.NoticePeriodDays,
            baseSalary: request.BaseSalary,
            currency: request.Currency,
            payFrequency: request.PayFrequency,
            workSchedule: request.WorkSchedule,
            workLocation: request.WorkLocation,
            documentFileRefId: request.DocumentFileRefId,
            notes: request.Notes,
            activateImmediately: request.ActivateImmediately);

        await dbContext.Contracts.AddAsync(contract, cancellationToken).ConfigureAwait(false);
        await dbContext.SaveChangesAsync(cancellationToken).ConfigureAwait(false);

        return contract.ReferenceId;
    }
}

public sealed class CreateContractCommandValidator : AbstractValidator<CreateContractCommand>
{
    public CreateContractCommandValidator()
    {
        RuleFor(x => x.EmployeeRefId).NotEmpty().MaximumLength(VillsourceId.KeySizes);
        RuleFor(x => x.EmploymentRefId)
            .MaximumLength(VillsourceId.KeySizes)
            .When(x => !string.IsNullOrWhiteSpace(x.EmploymentRefId));
        RuleFor(x => x.ContractNumber)
            .NotEmpty()
            .MaximumLength(ContractRules.MaxContractNumberLength)
            .Must(ContractRules.IsValidContractNumber)
            .WithMessage($"ContractNumber must be 2-{ContractRules.MaxContractNumberLength} uppercase alphanumeric characters, hyphens, underscores, or slashes.");
        RuleFor(x => x.ContractType)
            .NotEmpty()
            .Must(ContractType.IsValidKey)
            .WithMessage($"ContractType must be one of: {ContractType.AllowedKeysDescription}.");
        RuleFor(x => x.EndDate)
            .NotNull()
            .When(x => ContractType.IsValidKey(x.ContractType) && ContractType.FromKey(x.ContractType).RequiresEndDate)
            .WithMessage("EndDate is required for the selected ContractType.");
        RuleFor(x => x.EndDate)
            .GreaterThanOrEqualTo(x => x.StartDate)
            .When(x => x.EndDate.HasValue);
        RuleFor(x => x.ProbationDays).GreaterThanOrEqualTo(0).When(x => x.ProbationDays.HasValue);
        RuleFor(x => x.NoticePeriodDays).GreaterThanOrEqualTo(0).When(x => x.NoticePeriodDays.HasValue);
        RuleFor(x => x.BaseSalary).GreaterThanOrEqualTo(0m).When(x => x.BaseSalary.HasValue);
        RuleFor(x => x.Currency)
            .NotEmpty()
            .Length(ContractRules.MaxCurrencyLength)
            .When(x => x.BaseSalary.HasValue || !string.IsNullOrWhiteSpace(x.Currency));
        RuleFor(x => x.PayFrequency)
            .Must(PayFrequency.IsValidKey)
            .When(x => !string.IsNullOrWhiteSpace(x.PayFrequency))
            .WithMessage($"PayFrequency must be one of: {PayFrequency.AllowedKeysDescription}.");
        RuleFor(x => x.WorkSchedule).MaximumLength(ContractRules.MaxWorkScheduleLength)
            .When(x => !string.IsNullOrWhiteSpace(x.WorkSchedule));
        RuleFor(x => x.WorkLocation).MaximumLength(ContractRules.MaxWorkLocationLength)
            .When(x => !string.IsNullOrWhiteSpace(x.WorkLocation));
        RuleFor(x => x.DocumentFileRefId).MaximumLength(ContractRules.MaxDocumentFileRefIdLength)
            .When(x => !string.IsNullOrWhiteSpace(x.DocumentFileRefId));
        RuleFor(x => x.Notes).MaximumLength(ContractRules.MaxNotesLength)
            .When(x => !string.IsNullOrWhiteSpace(x.Notes));
    }
}

public sealed class UpdateContractCommandHandler(EmployeesDbContext dbContext)
    : ICommandHandler<UpdateContractCommand, string>
{
    public async ValueTask<string> Handle(UpdateContractCommand request, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(request);

        var contract = await dbContext.Contracts
                           .Include(c => c.Employee)
                           .FirstOrDefaultAsync(c => c.ReferenceId == request.RefId, cancellationToken)
                           .ConfigureAwait(false)
                       ?? throw new NotFoundException($"Employment contract '{request.RefId}' was not found.");

        var normalizedNumber = ContractRules.NormalizeAndValidateContractNumber(request.ContractNumber);
        if (!string.Equals(contract.ContractNumber, normalizedNumber, StringComparison.Ordinal))
        {
            var duplicateNumber = await dbContext.Contracts
                .AsNoTracking()
                .AnyAsync(
                    c => c.Id != contract.Id &&
                         c.LegalEntityRefId == contract.LegalEntityRefId &&
                         c.ContractNumber == normalizedNumber,
                    cancellationToken)
                .ConfigureAwait(false);

            if (duplicateNumber)
            {
                throw new ConflictException(
                    $"Contract number '{normalizedNumber}' already exists in legal entity '{contract.LegalEntityRefId}'.");
            }
        }

        Guid? employmentId = null;
        if (!string.IsNullOrWhiteSpace(request.EmploymentRefId))
        {
            var employmentRefId = request.EmploymentRefId.Trim();
            var employment = await dbContext.Employments
                                 .AsNoTracking()
                                 .Where(a => a.ReferenceId == employmentRefId)
                                 .Select(a => new { a.Id, a.EmployeeId })
                                 .FirstOrDefaultAsync(cancellationToken)
                                 .ConfigureAwait(false)
                             ?? throw new NotFoundException($"Employment '{employmentRefId}' was not found.");

            if (employment.EmployeeId != contract.EmployeeId)
            {
                throw new ConflictException(
                    $"Employment '{employmentRefId}' belongs to a different employee than contract '{contract.ReferenceId}'.");
            }

            employmentId = employment.Id;
        }

        if (contract.Update(
                contractNumber: normalizedNumber,
                contractType: request.ContractType,
                startDate: request.StartDate,
                employmentId: employmentId,
                endDate: request.EndDate,
                signedDate: request.SignedDate,
                probationDays: request.ProbationDays,
                noticePeriodDays: request.NoticePeriodDays,
                baseSalary: request.BaseSalary,
                currency: request.Currency,
                payFrequency: request.PayFrequency,
                workSchedule: request.WorkSchedule,
                workLocation: request.WorkLocation,
                documentFileRefId: request.DocumentFileRefId,
                notes: request.Notes))
        {
            await dbContext.SaveChangesAsync(cancellationToken).ConfigureAwait(false);
        }

        return contract.ReferenceId;
    }
}

public sealed class UpdateContractCommandValidator : AbstractValidator<UpdateContractCommand>
{
    public UpdateContractCommandValidator()
    {
        RuleFor(x => x.RefId).NotEmpty().MaximumLength(VillsourceId.KeySizes);
        RuleFor(x => x.EmploymentRefId)
            .MaximumLength(VillsourceId.KeySizes)
            .When(x => !string.IsNullOrWhiteSpace(x.EmploymentRefId));
        RuleFor(x => x.ContractNumber)
            .NotEmpty()
            .MaximumLength(ContractRules.MaxContractNumberLength)
            .Must(ContractRules.IsValidContractNumber)
            .WithMessage($"ContractNumber must be 2-{ContractRules.MaxContractNumberLength} uppercase alphanumeric characters, hyphens, underscores, or slashes.");
        RuleFor(x => x.ContractType)
            .NotEmpty()
            .Must(ContractType.IsValidKey)
            .WithMessage($"ContractType must be one of: {ContractType.AllowedKeysDescription}.");
        RuleFor(x => x.EndDate)
            .NotNull()
            .When(x => ContractType.IsValidKey(x.ContractType) && ContractType.FromKey(x.ContractType).RequiresEndDate)
            .WithMessage("EndDate is required for the selected ContractType.");
        RuleFor(x => x.EndDate)
            .GreaterThanOrEqualTo(x => x.StartDate)
            .When(x => x.EndDate.HasValue);
        RuleFor(x => x.ProbationDays).GreaterThanOrEqualTo(0).When(x => x.ProbationDays.HasValue);
        RuleFor(x => x.NoticePeriodDays).GreaterThanOrEqualTo(0).When(x => x.NoticePeriodDays.HasValue);
        RuleFor(x => x.BaseSalary).GreaterThanOrEqualTo(0m).When(x => x.BaseSalary.HasValue);
        RuleFor(x => x.Currency)
            .NotEmpty()
            .Length(ContractRules.MaxCurrencyLength)
            .When(x => x.BaseSalary.HasValue || !string.IsNullOrWhiteSpace(x.Currency));
        RuleFor(x => x.PayFrequency)
            .Must(PayFrequency.IsValidKey)
            .When(x => !string.IsNullOrWhiteSpace(x.PayFrequency))
            .WithMessage($"PayFrequency must be one of: {PayFrequency.AllowedKeysDescription}.");
        RuleFor(x => x.WorkSchedule).MaximumLength(ContractRules.MaxWorkScheduleLength)
            .When(x => !string.IsNullOrWhiteSpace(x.WorkSchedule));
        RuleFor(x => x.WorkLocation).MaximumLength(ContractRules.MaxWorkLocationLength)
            .When(x => !string.IsNullOrWhiteSpace(x.WorkLocation));
        RuleFor(x => x.DocumentFileRefId).MaximumLength(ContractRules.MaxDocumentFileRefIdLength)
            .When(x => !string.IsNullOrWhiteSpace(x.DocumentFileRefId));
        RuleFor(x => x.Notes).MaximumLength(ContractRules.MaxNotesLength)
            .When(x => !string.IsNullOrWhiteSpace(x.Notes));
    }
}

public sealed class ActivateContractCommandHandler(EmployeesDbContext dbContext)
    : ICommandHandler<ActivateContractCommand, string>
{
    public async ValueTask<string> Handle(ActivateContractCommand request, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(request);

        var contract = await dbContext.Contracts
                           .Include(c => c.Employee)
                           .FirstOrDefaultAsync(c => c.ReferenceId == request.RefId, cancellationToken)
                           .ConfigureAwait(false)
                       ?? throw new NotFoundException($"Employment contract '{request.RefId}' was not found.");

        if (contract.Employee?.Status == EmployeeStatus.Terminated.Key)
        {
            throw new ConflictException(
                $"Cannot activate contract '{contract.ReferenceId}' because the employee is terminated.");
        }

        contract.Activate(request.SignedDate);
        await dbContext.SaveChangesAsync(cancellationToken).ConfigureAwait(false);

        return contract.ReferenceId;
    }
}

public sealed class ActivateContractCommandValidator : AbstractValidator<ActivateContractCommand>
{
    public ActivateContractCommandValidator() =>
        RuleFor(x => x.RefId).NotEmpty().MaximumLength(VillsourceId.KeySizes);
}

public sealed class RenewContractCommandHandler(EmployeesDbContext dbContext)
    : ICommandHandler<RenewContractCommand, string>
{
    public async ValueTask<string> Handle(RenewContractCommand request, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(request);

        var existing = await dbContext.Contracts
                           .Include(c => c.Employee)
                           .FirstOrDefaultAsync(c => c.ReferenceId == request.RefId, cancellationToken)
                           .ConfigureAwait(false)
                       ?? throw new NotFoundException($"Employment contract '{request.RefId}' was not found.");

        var employee = existing.Employee
            ?? throw new NotFoundException($"Employee linked to contract '{request.RefId}' was not found.");

        if (employee.Status == EmployeeStatus.Terminated.Key)
        {
            throw new ConflictException(
                $"Cannot renew contract '{existing.ReferenceId}' because employee '{employee.ReferenceId}' is terminated.");
        }

        var normalizedNewNumber = ContractRules.NormalizeAndValidateContractNumber(request.NewContractNumber);
        var duplicateNumber = await dbContext.Contracts
            .AsNoTracking()
            .AnyAsync(
                c => c.LegalEntityRefId == existing.LegalEntityRefId && c.ContractNumber == normalizedNewNumber,
                cancellationToken)
            .ConfigureAwait(false);

        if (duplicateNumber)
        {
            throw new ConflictException(
                $"Contract number '{normalizedNewNumber}' already exists in legal entity '{existing.LegalEntityRefId}'.");
        }

        existing.MarkRenewed();

        var renewed = EmploymentContract.Create(
            employeeId: existing.EmployeeId,
            employeeRefId: employee.ReferenceId,
            legalEntityRefId: existing.LegalEntityRefId,
            contractNumber: normalizedNewNumber,
            contractType: request.ContractType,
            startDate: request.StartDate,
            employmentId: existing.EmploymentId,
            endDate: request.EndDate,
            signedDate: request.SignedDate,
            probationDays: request.ProbationDays,
            noticePeriodDays: request.NoticePeriodDays,
            baseSalary: request.BaseSalary,
            currency: request.Currency,
            payFrequency: request.PayFrequency,
            workSchedule: request.WorkSchedule,
            workLocation: request.WorkLocation,
            documentFileRefId: request.DocumentFileRefId,
            notes: request.Notes,
            activateImmediately: true);

        await dbContext.Contracts.AddAsync(renewed, cancellationToken).ConfigureAwait(false);
        await dbContext.SaveChangesAsync(cancellationToken).ConfigureAwait(false);

        return renewed.ReferenceId;
    }
}

public sealed class RenewContractCommandValidator : AbstractValidator<RenewContractCommand>
{
    public RenewContractCommandValidator()
    {
        RuleFor(x => x.RefId).NotEmpty().MaximumLength(VillsourceId.KeySizes);
        RuleFor(x => x.NewContractNumber)
            .NotEmpty()
            .MaximumLength(ContractRules.MaxContractNumberLength)
            .Must(ContractRules.IsValidContractNumber)
            .WithMessage($"NewContractNumber must be 2-{ContractRules.MaxContractNumberLength} uppercase alphanumeric characters, hyphens, underscores, or slashes.");
        RuleFor(x => x.ContractType)
            .NotEmpty()
            .Must(ContractType.IsValidKey)
            .WithMessage($"ContractType must be one of: {ContractType.AllowedKeysDescription}.");
        RuleFor(x => x.EndDate)
            .NotNull()
            .When(x => ContractType.IsValidKey(x.ContractType) && ContractType.FromKey(x.ContractType).RequiresEndDate)
            .WithMessage("EndDate is required for the selected ContractType.");
        RuleFor(x => x.EndDate)
            .GreaterThanOrEqualTo(x => x.StartDate)
            .When(x => x.EndDate.HasValue);
        RuleFor(x => x.ProbationDays).GreaterThanOrEqualTo(0).When(x => x.ProbationDays.HasValue);
        RuleFor(x => x.NoticePeriodDays).GreaterThanOrEqualTo(0).When(x => x.NoticePeriodDays.HasValue);
        RuleFor(x => x.BaseSalary).GreaterThanOrEqualTo(0m).When(x => x.BaseSalary.HasValue);
        RuleFor(x => x.Currency)
            .NotEmpty()
            .Length(ContractRules.MaxCurrencyLength)
            .When(x => x.BaseSalary.HasValue || !string.IsNullOrWhiteSpace(x.Currency));
        RuleFor(x => x.PayFrequency)
            .Must(PayFrequency.IsValidKey)
            .When(x => !string.IsNullOrWhiteSpace(x.PayFrequency))
            .WithMessage($"PayFrequency must be one of: {PayFrequency.AllowedKeysDescription}.");
        RuleFor(x => x.WorkSchedule).MaximumLength(ContractRules.MaxWorkScheduleLength)
            .When(x => !string.IsNullOrWhiteSpace(x.WorkSchedule));
        RuleFor(x => x.WorkLocation).MaximumLength(ContractRules.MaxWorkLocationLength)
            .When(x => !string.IsNullOrWhiteSpace(x.WorkLocation));
        RuleFor(x => x.DocumentFileRefId).MaximumLength(ContractRules.MaxDocumentFileRefIdLength)
            .When(x => !string.IsNullOrWhiteSpace(x.DocumentFileRefId));
        RuleFor(x => x.Notes).MaximumLength(ContractRules.MaxNotesLength)
            .When(x => !string.IsNullOrWhiteSpace(x.Notes));
    }
}

public sealed class TerminateContractCommandHandler(EmployeesDbContext dbContext)
    : ICommandHandler<TerminateContractCommand, string>
{
    public async ValueTask<string> Handle(TerminateContractCommand request, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(request);

        var contract = await dbContext.Contracts
                           .FirstOrDefaultAsync(c => c.ReferenceId == request.RefId, cancellationToken)
                           .ConfigureAwait(false)
                       ?? throw new NotFoundException($"Employment contract '{request.RefId}' was not found.");

        contract.Terminate(request.TerminationDate, request.Reason);
        await dbContext.SaveChangesAsync(cancellationToken).ConfigureAwait(false);

        return contract.ReferenceId;
    }
}

public sealed class TerminateContractCommandValidator : AbstractValidator<TerminateContractCommand>
{
    public TerminateContractCommandValidator()
    {
        RuleFor(x => x.RefId).NotEmpty().MaximumLength(VillsourceId.KeySizes);
        RuleFor(x => x.Reason)
            .MaximumLength(ContractRules.MaxTerminationReasonLength)
            .When(x => !string.IsNullOrWhiteSpace(x.Reason));
    }
}

public sealed class DeleteContractCommandHandler(EmployeesDbContext dbContext, ICurrentUser currentUser)
    : ICommandHandler<DeleteContractCommand, string>
{
    public async ValueTask<string> Handle(DeleteContractCommand request, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(request);

        var contract = await dbContext.Contracts
                           .FirstOrDefaultAsync(c => c.ReferenceId == request.RefId, cancellationToken)
                           .ConfigureAwait(false)
                       ?? throw new NotFoundException($"Employment contract '{request.RefId}' was not found.");

        if (contract.IsActive)
        {
            throw new ConflictException(
                $"Cannot delete active contract '{contract.ReferenceId}'. Terminate or renew it before deleting.");
        }

        contract.Delete(deletedBy: currentUser.GetUserId().ToString());
        await dbContext.SaveChangesAsync(cancellationToken).ConfigureAwait(false);

        return contract.ReferenceId;
    }
}

public sealed class DeleteContractCommandValidator : AbstractValidator<DeleteContractCommand>
{
    public DeleteContractCommandValidator() =>
        RuleFor(x => x.RefId).NotEmpty().MaximumLength(VillsourceId.KeySizes);
}

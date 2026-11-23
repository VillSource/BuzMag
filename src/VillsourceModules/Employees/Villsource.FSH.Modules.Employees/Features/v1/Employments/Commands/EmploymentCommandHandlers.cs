using FluentValidation;
using FSH.Framework.Core.Context;
using FSH.Framework.Core.Exceptions;
using Mediator;
using Microsoft.EntityFrameworkCore;
using Villsource.FSH.Exceptions;
using Villsource.FSH.Modules.Employees.Contracts.Constants;
using Villsource.FSH.Modules.Employees.Contracts.v1.Employments.Commands;
using Villsource.FSH.Modules.Employees.Data;
using Villsource.FSH.Modules.Employees.Domain.Employees;
using Villsource.FSH.Modules.Employees.Domain.Employments;
using Villsource.FSH.Modules.Organization.Contracts.v1.Positions.Queries;
using Villsource.Tool.UniqueKey;

namespace Villsource.FSH.Modules.Employees.Features.v1.Employments.Commands;

public sealed class AssignEmploymentCommandHandler(EmployeesDbContext dbContext, ISender sender)
    : ICommandHandler<AssignEmploymentCommand, string>
{
    public async ValueTask<string> Handle(AssignEmploymentCommand request, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(request);

        var empRefId = request.EmployeeRefId.Trim();
        var posRefId = request.PositionRefId.Trim();

        var employee = await dbContext.Employees
                           .Include(e => e.Employments)
                           .FirstOrDefaultAsync(e => e.ReferenceId == empRefId, cancellationToken)
                           .ConfigureAwait(false)
                       ?? throw new NotFoundException($"Employee '{empRefId}' was not found.");

        if (employee.Status == EmployeeStatus.Terminated.Key)
        {
            throw new ConflictException($"Cannot assign an employment position to terminated employee '{empRefId}'.");
        }

        var position = await sender.Send(new GetPositionByRefIdQuery(posRefId), cancellationToken).ConfigureAwait(false);
        if (!position.IsActive)
        {
            throw new ConflictException($"Position '{posRefId}' ({position.Code}) is inactive and cannot be assigned.");
        }

        if (string.IsNullOrWhiteSpace(position.OrgUnitRefId))
        {
            throw new ConflictException($"Position '{posRefId}' ({position.Code}) does not have an assigned organization unit.");
        }

        var assignmentType = EmploymentAssignmentType.FromKey(request.AssignmentType);
        if (request.IsPrimary && assignmentType == EmploymentAssignmentType.Acting)
        {
            throw new ConflictException("An Acting employment cannot be marked as Primary.");
        }

        if (request.IsPrimary &&
            !string.Equals(position.LegalEntityRefId, employee.LegalEntityRefId, StringComparison.Ordinal))
        {
            throw new ConflictException(
                $"Primary employment position '{posRefId}' belongs to legal entity '{position.LegalEntityRefId}', which does not match employee legal entity '{employee.LegalEntityRefId}'.");
        }

        var existingPrimaries = employee.Employments
            .Where(a => !a.IsDeleted && a.IsActive && a.IsPrimary)
            .ToList();

        if (request.IsPrimary && existingPrimaries.Count > 0)
        {
            if (!request.EndExistingPrimary)
            {
                throw new ConflictException(
                    $"Employee '{empRefId}' already has an active primary employment. Set EndExistingPrimary = true or end the existing primary employment first.");
            }

            foreach (var existing in existingPrimaries)
            {
                existing.End(request.EffectiveFrom, "Replaced by new primary employment");
            }
        }

        if (employee.Employments.Any(a =>
                !a.IsDeleted &&
                a.IsActive &&
                string.Equals(a.PositionRefId, position.RefId, StringComparison.Ordinal) &&
                !(request.EndExistingPrimary && a.IsPrimary)))
        {
            throw new ConflictException($"Employee '{empRefId}' already holds an active employment in position '{position.RefId}'.");
        }

        var (utcFrom, utcTo) = EmploymentRules.NormalizeAndValidateValidity(request.EffectiveFrom, request.EffectiveTo);

        if (assignmentType.ConsumesHeadcount)
        {
            var actingKey = EmploymentAssignmentType.Acting.Key;
            var activeOccupied = await dbContext.Employments
                .AsNoTracking()
                .CountAsync(
                    a => a.PositionRefId == position.RefId &&
                         a.IsActive &&
                         a.AssignmentType != actingKey &&
                         (!request.EndExistingPrimary || a.EmployeeId != employee.Id || !a.IsPrimary) &&
                         (!a.EffectiveTo.HasValue || a.EffectiveTo.Value >= utcFrom) &&
                         (!utcTo.HasValue || a.EffectiveFrom <= utcTo.Value) &&
                         a.Employee != null &&
                         !a.Employee.IsDeleted &&
                         a.Employee.IsActive,
                    cancellationToken)
                .ConfigureAwait(false);

            if (activeOccupied >= position.HeadcountCapacity)
            {
                throw new ConflictException(
                    $"Position '{position.RefId}' ({position.Code}) has reached its headcount capacity of {position.HeadcountCapacity}.");
            }
        }

        Domain.Contracts.EmploymentContract? contractToMap = null;
        if (!string.IsNullOrWhiteSpace(request.ContractRefId))
        {
            var contractRefId = request.ContractRefId.Trim();
            contractToMap = await dbContext.Contracts
                                .FirstOrDefaultAsync(c => c.ReferenceId == contractRefId, cancellationToken)
                                .ConfigureAwait(false)
                            ?? throw new NotFoundException($"Employment contract '{contractRefId}' was not found.");

            if (contractToMap.EmployeeId != employee.Id)
            {
                throw new ConflictException(
                    $"Employment contract '{contractRefId}' belongs to a different employee.");
            }
        }

        var employment = Employment.Create(
            employeeId: employee.Id,
            employeeRefId: employee.ReferenceId,
            positionRefId: position.RefId,
            positionCode: position.Code,
            positionTitle: position.Title,
            legalEntityRefId: position.LegalEntityRefId,
            orgUnitRefId: position.OrgUnitRefId,
            assignmentType: assignmentType.Key,
            isPrimary: request.IsPrimary,
            effectiveFrom: request.EffectiveFrom,
            effectiveTo: request.EffectiveTo,
            ftePercentage: request.FtePercentage,
            reason: request.Reason);

        await dbContext.Employments.AddAsync(employment, cancellationToken).ConfigureAwait(false);
        contractToMap?.MapEmployment(employment.Id);
        await dbContext.SaveChangesAsync(cancellationToken).ConfigureAwait(false);

        return employment.ReferenceId;
    }
}

public sealed class AssignEmploymentCommandValidator : AbstractValidator<AssignEmploymentCommand>
{
    public AssignEmploymentCommandValidator()
    {
        RuleFor(x => x.EmployeeRefId).NotEmpty().MaximumLength(VillsourceId.KeySizes);
        RuleFor(x => x.PositionRefId).NotEmpty().MaximumLength(VillsourceId.KeySizes);
        RuleFor(x => x.AssignmentType)
            .NotEmpty()
            .Must(EmploymentAssignmentType.IsValidKey)
            .WithMessage($"AssignmentType must be one of: {EmploymentAssignmentType.AllowedKeysDescription}.");
        RuleFor(x => x.FtePercentage)
            .InclusiveBetween(EmploymentRules.MinFtePercentage, EmploymentRules.MaxFtePercentage);
        RuleFor(x => x.EffectiveTo)
            .GreaterThanOrEqualTo(x => x.EffectiveFrom)
            .When(x => x.EffectiveTo.HasValue);
        RuleFor(x => x.Reason)
            .MaximumLength(EmploymentRules.MaxReasonLength)
            .When(x => !string.IsNullOrWhiteSpace(x.Reason));
        RuleFor(x => x.ContractRefId)
            .MaximumLength(VillsourceId.KeySizes)
            .When(x => !string.IsNullOrWhiteSpace(x.ContractRefId));
    }
}

public sealed class UpdateEmploymentCommandHandler(EmployeesDbContext dbContext, ISender sender)
    : ICommandHandler<UpdateEmploymentCommand, string>
{
    public async ValueTask<string> Handle(UpdateEmploymentCommand request, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(request);

        var employment = await dbContext.Employments
                             .Include(a => a.Employee)
                             .FirstOrDefaultAsync(a => a.ReferenceId == request.RefId, cancellationToken)
                             .ConfigureAwait(false)
                         ?? throw new NotFoundException($"Employment '{request.RefId}' was not found.");

        var employee = employment.Employee
            ?? throw new NotFoundException($"Employee linked to employment '{request.RefId}' was not found.");

        var resolvedType = EmploymentAssignmentType.FromKey(request.AssignmentType);
        if (request.IsPrimary && resolvedType == EmploymentAssignmentType.Acting)
        {
            throw new ConflictException("An Acting employment cannot be marked as Primary.");
        }

        if (request.IsPrimary &&
            !string.Equals(employment.LegalEntityRefId, employee.LegalEntityRefId, StringComparison.Ordinal))
        {
            throw new ConflictException(
                $"Primary employment position belongs to legal entity '{employment.LegalEntityRefId}', which does not match employee legal entity '{employee.LegalEntityRefId}'.");
        }

        if (request.IsPrimary && !employment.IsPrimary)
        {
            var hasOtherPrimary = await dbContext.Employments
                .AsNoTracking()
                .AnyAsync(
                    a => a.EmployeeId == employment.EmployeeId &&
                         a.Id != employment.Id &&
                         a.IsActive &&
                         a.IsPrimary,
                    cancellationToken)
                .ConfigureAwait(false);

            if (hasOtherPrimary)
            {
                throw new ConflictException(
                    $"Employee '{employee.ReferenceId}' already has another active primary employment. Use SetPrimaryEmployment to switch primary roles.");
            }
        }

        var wasConsuming = employment.AssignmentType != EmploymentAssignmentType.Acting.Key;
        if (employment.IsActive && resolvedType.ConsumesHeadcount && !wasConsuming)
        {
            var position = await sender.Send(new GetPositionByRefIdQuery(employment.PositionRefId), cancellationToken)
                .ConfigureAwait(false);

            var actingKey = EmploymentAssignmentType.Acting.Key;
            var occupied = await dbContext.Employments
                .AsNoTracking()
                .CountAsync(
                    a => a.PositionRefId == employment.PositionRefId &&
                         a.Id != employment.Id &&
                         a.IsActive &&
                         a.AssignmentType != actingKey &&
                         a.Employee != null &&
                         !a.Employee.IsDeleted &&
                         a.Employee.IsActive,
                    cancellationToken)
                .ConfigureAwait(false);

            if (occupied >= position.HeadcountCapacity)
            {
                throw new ConflictException(
                    $"Position '{position.RefId}' ({position.Code}) has reached its headcount capacity of {position.HeadcountCapacity}.");
            }
        }

        if (employment.Update(
                assignmentType: resolvedType.Key,
                isPrimary: request.IsPrimary,
                effectiveFrom: request.EffectiveFrom,
                effectiveTo: request.EffectiveTo,
                ftePercentage: request.FtePercentage,
                reason: request.Reason))
        {
            await dbContext.SaveChangesAsync(cancellationToken).ConfigureAwait(false);
        }

        return employment.ReferenceId;
    }
}

public sealed class UpdateEmploymentCommandValidator : AbstractValidator<UpdateEmploymentCommand>
{
    public UpdateEmploymentCommandValidator()
    {
        RuleFor(x => x.RefId).NotEmpty().MaximumLength(VillsourceId.KeySizes);
        RuleFor(x => x.AssignmentType)
            .NotEmpty()
            .Must(EmploymentAssignmentType.IsValidKey)
            .WithMessage($"AssignmentType must be one of: {EmploymentAssignmentType.AllowedKeysDescription}.");
        RuleFor(x => x.FtePercentage)
            .InclusiveBetween(EmploymentRules.MinFtePercentage, EmploymentRules.MaxFtePercentage);
        RuleFor(x => x.EffectiveTo)
            .GreaterThanOrEqualTo(x => x.EffectiveFrom)
            .When(x => x.EffectiveTo.HasValue);
        RuleFor(x => x.Reason)
            .MaximumLength(EmploymentRules.MaxReasonLength)
            .When(x => !string.IsNullOrWhiteSpace(x.Reason));
    }
}

public sealed class EndEmploymentCommandHandler(EmployeesDbContext dbContext)
    : ICommandHandler<EndEmploymentCommand, string>
{
    public async ValueTask<string> Handle(EndEmploymentCommand request, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(request);

        var employment = await dbContext.Employments
                             .Include(a => a.Employee)
                             .FirstOrDefaultAsync(a => a.ReferenceId == request.RefId, cancellationToken)
                             .ConfigureAwait(false)
                         ?? throw new NotFoundException($"Employment '{request.RefId}' was not found.");

        if (employment.IsActive)
        {
            employment.End(request.EffectiveTo, request.Reason);
            await dbContext.SaveChangesAsync(cancellationToken).ConfigureAwait(false);
        }

        return employment.ReferenceId;
    }
}

public sealed class EndEmploymentCommandValidator : AbstractValidator<EndEmploymentCommand>
{
    public EndEmploymentCommandValidator()
    {
        RuleFor(x => x.RefId).NotEmpty().MaximumLength(VillsourceId.KeySizes);
        RuleFor(x => x.Reason)
            .MaximumLength(EmploymentRules.MaxReasonLength)
            .When(x => !string.IsNullOrWhiteSpace(x.Reason));
    }
}

public sealed class SetPrimaryEmploymentCommandHandler(EmployeesDbContext dbContext)
    : ICommandHandler<SetPrimaryEmploymentCommand, string>
{
    public async ValueTask<string> Handle(SetPrimaryEmploymentCommand request, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(request);

        var employment = await dbContext.Employments
                             .Include(a => a.Employee)
                             .FirstOrDefaultAsync(a => a.ReferenceId == request.RefId, cancellationToken)
                             .ConfigureAwait(false)
                         ?? throw new NotFoundException($"Employment '{request.RefId}' was not found.");

        var employee = employment.Employee
            ?? throw new NotFoundException($"Employee linked to employment '{request.RefId}' was not found.");

        if (!string.Equals(employment.LegalEntityRefId, employee.LegalEntityRefId, StringComparison.Ordinal))
        {
            throw new ConflictException(
                $"Cannot promote employment '{employment.ReferenceId}' to Primary because it belongs to legal entity '{employment.LegalEntityRefId}', not employee legal entity '{employee.LegalEntityRefId}'.");
        }

        var existingPrimaries = await dbContext.Employments
            .Where(a => a.EmployeeId == employment.EmployeeId && a.Id != employment.Id && a.IsActive && a.IsPrimary)
            .ToListAsync(cancellationToken)
            .ConfigureAwait(false);

        foreach (var other in existingPrimaries)
        {
            other.DemoteFromPrimary();
        }

        employment.PromoteToPrimary();
        await dbContext.SaveChangesAsync(cancellationToken).ConfigureAwait(false);

        return employment.ReferenceId;
    }
}

public sealed class SetPrimaryEmploymentCommandValidator : AbstractValidator<SetPrimaryEmploymentCommand>
{
    public SetPrimaryEmploymentCommandValidator() =>
        RuleFor(x => x.RefId).NotEmpty().MaximumLength(VillsourceId.KeySizes);
}

public sealed class MapEmploymentContractCommandHandler(EmployeesDbContext dbContext)
    : ICommandHandler<MapEmploymentContractCommand, string>
{
    public async ValueTask<string> Handle(MapEmploymentContractCommand request, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(request);

        var employment = await dbContext.Employments
                             .FirstOrDefaultAsync(a => a.ReferenceId == request.RefId, cancellationToken)
                             .ConfigureAwait(false)
                         ?? throw new NotFoundException($"Employment '{request.RefId}' was not found.");

        if (string.IsNullOrWhiteSpace(request.ContractRefId))
        {
            var currentlyMapped = await dbContext.Contracts
                .Where(c => c.EmploymentId == employment.Id)
                .ToListAsync(cancellationToken)
                .ConfigureAwait(false);

            foreach (var contract in currentlyMapped)
            {
                contract.MapEmployment(null);
            }

            if (currentlyMapped.Count > 0)
            {
                await dbContext.SaveChangesAsync(cancellationToken).ConfigureAwait(false);
            }

            return employment.ReferenceId;
        }

        var contractRefId = request.ContractRefId.Trim();
        var targetContract = await dbContext.Contracts
                                 .FirstOrDefaultAsync(c => c.ReferenceId == contractRefId, cancellationToken)
                                 .ConfigureAwait(false)
                             ?? throw new NotFoundException($"Employment contract '{contractRefId}' was not found.");

        if (targetContract.EmployeeId != employment.EmployeeId)
        {
            throw new ConflictException(
                $"Cannot map contract '{contractRefId}' to employment '{employment.ReferenceId}' because they belong to different employees.");
        }

        targetContract.MapEmployment(employment.Id);
        await dbContext.SaveChangesAsync(cancellationToken).ConfigureAwait(false);

        return employment.ReferenceId;
    }
}

public sealed class MapEmploymentContractCommandValidator : AbstractValidator<MapEmploymentContractCommand>
{
    public MapEmploymentContractCommandValidator()
    {
        RuleFor(x => x.RefId).NotEmpty().MaximumLength(VillsourceId.KeySizes);
        RuleFor(x => x.ContractRefId)
            .MaximumLength(VillsourceId.KeySizes)
            .When(x => !string.IsNullOrWhiteSpace(x.ContractRefId));
    }
}

public sealed class DeleteEmploymentCommandHandler(EmployeesDbContext dbContext, ICurrentUser currentUser)
    : ICommandHandler<DeleteEmploymentCommand, string>
{
    public async ValueTask<string> Handle(DeleteEmploymentCommand request, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(request);

        var employment = await dbContext.Employments
                             .Include(a => a.Contracts)
                             .FirstOrDefaultAsync(a => a.ReferenceId == request.RefId, cancellationToken)
                             .ConfigureAwait(false)
                         ?? throw new NotFoundException($"Employment '{request.RefId}' was not found.");

        if (employment.IsActive)
        {
            throw new ConflictException(
                $"Cannot delete active employment '{employment.ReferenceId}'. End it before deleting.");
        }

        foreach (var contract in employment.Contracts.Where(c => !c.IsDeleted))
        {
            contract.MapEmployment(null);
        }

        employment.Delete(deletedBy: currentUser.GetUserId().ToString());
        await dbContext.SaveChangesAsync(cancellationToken).ConfigureAwait(false);

        return employment.ReferenceId;
    }
}

public sealed class DeleteEmploymentCommandValidator : AbstractValidator<DeleteEmploymentCommand>
{
    public DeleteEmploymentCommandValidator() =>
        RuleFor(x => x.RefId).NotEmpty().MaximumLength(VillsourceId.KeySizes);
}

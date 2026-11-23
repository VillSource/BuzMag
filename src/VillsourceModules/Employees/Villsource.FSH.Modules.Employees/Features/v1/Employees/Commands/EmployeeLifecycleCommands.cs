using FluentValidation;
using FSH.Framework.Core.Context;
using FSH.Framework.Core.Exceptions;
using FSH.Modules.Identity.Contracts.Services;
using Mediator;
using Microsoft.EntityFrameworkCore;
using Villsource.FSH.Exceptions;
using Villsource.FSH.Modules.Employees.Contracts.Constants;
using Villsource.FSH.Modules.Employees.Contracts.v1.Employees.Commands;
using Villsource.FSH.Modules.Employees.Data;
using Villsource.FSH.Modules.Employees.Domain.Employees;
using Villsource.Tool.UniqueKey;

namespace Villsource.FSH.Modules.Employees.Features.v1.Employees.Commands;

public sealed class UpdateEmployeeStatusCommandHandler(EmployeesDbContext dbContext)
    : ICommandHandler<UpdateEmployeeStatusCommand, string>
{
    public async ValueTask<string> Handle(UpdateEmployeeStatusCommand request, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(request);

        var employee = await dbContext.Employees
                           .FirstOrDefaultAsync(e => e.ReferenceId == request.RefId, cancellationToken)
                           .ConfigureAwait(false)
                       ?? throw new NotFoundException($"Employee '{request.RefId}' was not found.");

        employee.ChangeStatus(request.Status);
        await dbContext.SaveChangesAsync(cancellationToken).ConfigureAwait(false);

        return employee.ReferenceId;
    }
}

public sealed class UpdateEmployeeStatusCommandValidator : AbstractValidator<UpdateEmployeeStatusCommand>
{
    public UpdateEmployeeStatusCommandValidator()
    {
        RuleFor(x => x.RefId).NotEmpty().MaximumLength(VillsourceId.KeySizes);
        RuleFor(x => x.Status)
            .NotEmpty()
            .Must(EmployeeStatus.IsValidKey)
            .Must(s => !string.Equals(s?.Trim(), EmployeeStatus.Terminated.Key, StringComparison.OrdinalIgnoreCase))
            .WithMessage($"Status must be one of: {EmployeeStatus.AllowedKeysDescription} (use Terminate endpoint for {EmployeeStatus.Terminated.Key}).");
    }
}

public sealed class BindEmployeeUserCommandHandler(EmployeesDbContext dbContext, IUserService userService)
    : ICommandHandler<BindEmployeeUserCommand, string>
{
    public async ValueTask<string> Handle(BindEmployeeUserCommand request, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(request);

        var normalizedUserId = request.UserId.Trim();
        _ = await userService.GetAsync(normalizedUserId, cancellationToken).ConfigureAwait(false);

        var target = await dbContext.Employees
                         .Where(e => e.ReferenceId == request.RefId)
                         .Select(e => new
                         {
                             Entity = e,
                             UserBoundElsewhere = dbContext.Employees.Any(other =>
                                 other.Id != e.Id && other.UserId == normalizedUserId)
                         })
                         .FirstOrDefaultAsync(cancellationToken)
                         .ConfigureAwait(false)
                     ?? throw new NotFoundException($"Employee '{request.RefId}' was not found.");

        if (target.UserBoundElsewhere)
        {
            throw new ConflictException($"User '{normalizedUserId}' is already bound to another employee.");
        }

        if (target.Entity.BindUser(normalizedUserId))
        {
            await dbContext.SaveChangesAsync(cancellationToken).ConfigureAwait(false);
        }

        return target.Entity.ReferenceId;
    }
}

public sealed class BindEmployeeUserCommandValidator : AbstractValidator<BindEmployeeUserCommand>
{
    public BindEmployeeUserCommandValidator()
    {
        RuleFor(x => x.RefId).NotEmpty().MaximumLength(VillsourceId.KeySizes);
        RuleFor(x => x.UserId).NotEmpty().MaximumLength(EmployeeRules.MaxUserIdLength);
    }
}

public sealed class UnbindEmployeeUserCommandHandler(EmployeesDbContext dbContext)
    : ICommandHandler<UnbindEmployeeUserCommand, string>
{
    public async ValueTask<string> Handle(UnbindEmployeeUserCommand request, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(request);

        var employee = await dbContext.Employees
                           .FirstOrDefaultAsync(e => e.ReferenceId == request.RefId, cancellationToken)
                           .ConfigureAwait(false)
                       ?? throw new NotFoundException($"Employee '{request.RefId}' was not found.");

        if (employee.UnbindUser())
        {
            await dbContext.SaveChangesAsync(cancellationToken).ConfigureAwait(false);
        }

        return employee.ReferenceId;
    }
}

public sealed class UnbindEmployeeUserCommandValidator : AbstractValidator<UnbindEmployeeUserCommand>
{
    public UnbindEmployeeUserCommandValidator() =>
        RuleFor(x => x.RefId).NotEmpty().MaximumLength(VillsourceId.KeySizes);
}

public sealed class ActivateEmployeeCommandHandler(EmployeesDbContext dbContext)
    : ICommandHandler<ActivateEmployeeCommand, string>
{
    public async ValueTask<string> Handle(ActivateEmployeeCommand request, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(request);

        var employee = await dbContext.Employees
                           .FirstOrDefaultAsync(e => e.ReferenceId == request.RefId, cancellationToken)
                           .ConfigureAwait(false)
                       ?? throw new NotFoundException($"Employee '{request.RefId}' was not found.");

        if (!employee.IsActive)
        {
            employee.Activate();
            await dbContext.SaveChangesAsync(cancellationToken).ConfigureAwait(false);
        }

        return employee.ReferenceId;
    }
}

public sealed class ActivateEmployeeCommandValidator : AbstractValidator<ActivateEmployeeCommand>
{
    public ActivateEmployeeCommandValidator() =>
        RuleFor(x => x.RefId).NotEmpty().MaximumLength(VillsourceId.KeySizes);
}

public sealed class DeactivateEmployeeCommandHandler(EmployeesDbContext dbContext)
    : ICommandHandler<DeactivateEmployeeCommand, string>
{
    public async ValueTask<string> Handle(DeactivateEmployeeCommand request, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(request);

        var employee = await dbContext.Employees
                           .FirstOrDefaultAsync(e => e.ReferenceId == request.RefId, cancellationToken)
                           .ConfigureAwait(false)
                       ?? throw new NotFoundException($"Employee '{request.RefId}' was not found.");

        if (employee.IsActive)
        {
            employee.Deactivate();
            await dbContext.SaveChangesAsync(cancellationToken).ConfigureAwait(false);
        }

        return employee.ReferenceId;
    }
}

public sealed class DeactivateEmployeeCommandValidator : AbstractValidator<DeactivateEmployeeCommand>
{
    public DeactivateEmployeeCommandValidator() =>
        RuleFor(x => x.RefId).NotEmpty().MaximumLength(VillsourceId.KeySizes);
}

public sealed class TerminateEmployeeCommandHandler(EmployeesDbContext dbContext)
    : ICommandHandler<TerminateEmployeeCommand, string>
{
    public async ValueTask<string> Handle(TerminateEmployeeCommand request, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(request);

        var employee = await dbContext.Employees
                           .Include(e => e.Employments)
                           .Include(e => e.Contracts)
                           .FirstOrDefaultAsync(e => e.ReferenceId == request.RefId, cancellationToken)
                           .ConfigureAwait(false)
                       ?? throw new NotFoundException($"Employee '{request.RefId}' was not found.");

        employee.Terminate(request.TerminationDate, request.Reason);
        await dbContext.SaveChangesAsync(cancellationToken).ConfigureAwait(false);

        return employee.ReferenceId;
    }
}

public sealed class TerminateEmployeeCommandValidator : AbstractValidator<TerminateEmployeeCommand>
{
    public TerminateEmployeeCommandValidator()
    {
        RuleFor(x => x.RefId).NotEmpty().MaximumLength(VillsourceId.KeySizes);
        RuleFor(x => x.Reason).MaximumLength(EmployeeRules.MaxTerminationReasonLength)
            .When(x => !string.IsNullOrWhiteSpace(x.Reason));
    }
}

public sealed class DeleteEmployeeCommandHandler(EmployeesDbContext dbContext, ICurrentUser currentUser)
    : ICommandHandler<DeleteEmployeeCommand, string>
{
    public async ValueTask<string> Handle(DeleteEmployeeCommand request, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(request);

        var employee = await dbContext.Employees
                           .Include(e => e.Employments)
                           .Include(e => e.Contracts)
                           .FirstOrDefaultAsync(e => e.ReferenceId == request.RefId, cancellationToken)
                           .ConfigureAwait(false)
                       ?? throw new NotFoundException($"Employee '{request.RefId}' was not found.");

        employee.Delete(deletedBy: currentUser.GetUserId().ToString());
        await dbContext.SaveChangesAsync(cancellationToken).ConfigureAwait(false);

        return employee.ReferenceId;
    }
}

public sealed class DeleteEmployeeCommandValidator : AbstractValidator<DeleteEmployeeCommand>
{
    public DeleteEmployeeCommandValidator() =>
        RuleFor(x => x.RefId).NotEmpty().MaximumLength(VillsourceId.KeySizes);
}

using System.Net;
using FluentValidation;
using FSH.Framework.Core.Exceptions;
using FSH.Framework.Shared.Persistence;
using Mediator;
using Microsoft.EntityFrameworkCore;
using Villsource.BuzMag.Leave.Contracts.v1.LeaveTypes;
using Villsource.BuzMag.Leave.Data;
using Villsource.BuzMag.Leave.Domain;
using Villsource.BuzMag.Leave.Domain.LeaveTypes;

namespace Villsource.BuzMag.Leave.Features.v1.LeaveTypes;

public sealed class CreateLeaveTypeCommandValidator : AbstractValidator<CreateLeaveTypeCommand>
{
    public CreateLeaveTypeCommandValidator()
    {
        RuleFor(x => x.Code).NotEmpty().MaximumLength(LeaveRules.MaxCodeLength);
        RuleFor(x => x.Name).NotEmpty().MaximumLength(LeaveRules.MaxNameLength);
        RuleFor(x => x.InternationalName).MaximumLength(LeaveRules.MaxNameLength);
    }
}

public sealed class CreateLeaveTypeCommandHandler(LeaveDbContext dbContext)
    : ICommandHandler<CreateLeaveTypeCommand, string>
{
    public async ValueTask<string> Handle(CreateLeaveTypeCommand command, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(command);

        string normalizedCode = LeaveRules.NormalizeCode(command.Code, nameof(command.Code));
        bool exists = await dbContext.LeaveTypes
            .AnyAsync(x => x.Code == normalizedCode, cancellationToken)
            .ConfigureAwait(false);

        if (exists)
        {
            throw new CustomException($"Leave type with code '{normalizedCode}' already exists.", [], HttpStatusCode.Conflict);
        }

        var entity = LeaveType.Create(
            command.Code,
            command.Name,
            command.InternationalName,
            command.IsPaid,
            command.AllowFullDay,
            command.AllowHalfDay,
            command.AllowHour,
            command.CountWeeklyOffAsLeave,
            command.CountPublicHolidayAsLeave,
            command.RequiresAttachment,
            command.AllowNegativeBalance,
            command.IsCompOff);

        await dbContext.LeaveTypes.AddAsync(entity, cancellationToken).ConfigureAwait(false);
        await dbContext.SaveChangesAsync(cancellationToken).ConfigureAwait(false);
        return entity.ReferenceId;
    }
}

public sealed class UpdateLeaveTypeCommandValidator : AbstractValidator<UpdateLeaveTypeCommand>
{
    public UpdateLeaveTypeCommandValidator()
    {
        RuleFor(x => x.RefId).NotEmpty();
        RuleFor(x => x.Name).NotEmpty().MaximumLength(LeaveRules.MaxNameLength);
        RuleFor(x => x.InternationalName).MaximumLength(LeaveRules.MaxNameLength);
    }
}

public sealed class UpdateLeaveTypeCommandHandler(LeaveDbContext dbContext)
    : ICommandHandler<UpdateLeaveTypeCommand, Unit>
{
    public async ValueTask<Unit> Handle(UpdateLeaveTypeCommand command, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(command);

        string refId = command.RefId.Trim();
        var entity = await dbContext.LeaveTypes
            .FirstOrDefaultAsync(x => x.ReferenceId == refId, cancellationToken)
            .ConfigureAwait(false)
            ?? throw new NotFoundException($"Leave type '{refId}' was not found.");

        entity.Update(
            command.Name,
            command.InternationalName,
            command.IsPaid,
            command.AllowFullDay,
            command.AllowHalfDay,
            command.AllowHour,
            command.CountWeeklyOffAsLeave,
            command.CountPublicHolidayAsLeave,
            command.RequiresAttachment,
            command.AllowNegativeBalance,
            command.IsCompOff);

        await dbContext.SaveChangesAsync(cancellationToken).ConfigureAwait(false);
        return Unit.Value;
    }
}

public sealed class ActivateLeaveTypeCommandValidator : AbstractValidator<ActivateLeaveTypeCommand>
{
    public ActivateLeaveTypeCommandValidator() => RuleFor(x => x.RefId).NotEmpty();
}

public sealed class ActivateLeaveTypeCommandHandler(LeaveDbContext dbContext)
    : ICommandHandler<ActivateLeaveTypeCommand, Unit>
{
    public async ValueTask<Unit> Handle(ActivateLeaveTypeCommand command, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(command);

        string refId = command.RefId.Trim();
        var entity = await dbContext.LeaveTypes
            .FirstOrDefaultAsync(x => x.ReferenceId == refId, cancellationToken)
            .ConfigureAwait(false)
            ?? throw new NotFoundException($"Leave type '{refId}' was not found.");

        entity.Activate();
        await dbContext.SaveChangesAsync(cancellationToken).ConfigureAwait(false);
        return Unit.Value;
    }
}

public sealed class DeactivateLeaveTypeCommandValidator : AbstractValidator<DeactivateLeaveTypeCommand>
{
    public DeactivateLeaveTypeCommandValidator() => RuleFor(x => x.RefId).NotEmpty();
}

public sealed class DeactivateLeaveTypeCommandHandler(LeaveDbContext dbContext)
    : ICommandHandler<DeactivateLeaveTypeCommand, Unit>
{
    public async ValueTask<Unit> Handle(DeactivateLeaveTypeCommand command, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(command);

        string refId = command.RefId.Trim();
        var entity = await dbContext.LeaveTypes
            .FirstOrDefaultAsync(x => x.ReferenceId == refId, cancellationToken)
            .ConfigureAwait(false)
            ?? throw new NotFoundException($"Leave type '{refId}' was not found.");

        entity.Deactivate();
        await dbContext.SaveChangesAsync(cancellationToken).ConfigureAwait(false);
        return Unit.Value;
    }
}

public sealed class DeleteLeaveTypeCommandValidator : AbstractValidator<DeleteLeaveTypeCommand>
{
    public DeleteLeaveTypeCommandValidator() => RuleFor(x => x.RefId).NotEmpty();
}

public sealed class DeleteLeaveTypeCommandHandler(LeaveDbContext dbContext)
    : ICommandHandler<DeleteLeaveTypeCommand, Unit>
{
    public async ValueTask<Unit> Handle(DeleteLeaveTypeCommand command, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(command);

        string refId = command.RefId.Trim();
        var entity = await dbContext.LeaveTypes
            .FirstOrDefaultAsync(x => x.ReferenceId == refId, cancellationToken)
            .ConfigureAwait(false)
            ?? throw new NotFoundException($"Leave type '{refId}' was not found.");

        bool hasRequests = await dbContext.LeaveRequests
            .AnyAsync(x => x.LeaveTypeId == entity.Id, cancellationToken)
            .ConfigureAwait(false);

        if (hasRequests)
        {
            throw new CustomException(
                $"Leave type '{entity.Code}' cannot be deleted because it is referenced by existing leave requests.",
                [],
                HttpStatusCode.Conflict);
        }

        bool hasBalances = await dbContext.LeaveBalances
            .AnyAsync(x => x.LeaveTypeId == entity.Id, cancellationToken)
            .ConfigureAwait(false);

        if (hasBalances)
        {
            throw new CustomException(
                $"Leave type '{entity.Code}' cannot be deleted because it is referenced by existing leave balances.",
                [],
                HttpStatusCode.Conflict);
        }

        entity.Delete(null);
        await dbContext.SaveChangesAsync(cancellationToken).ConfigureAwait(false);
        return Unit.Value;
    }
}

public sealed class GetLeaveTypeByRefIdQueryHandler(LeaveDbContext dbContext)
    : IQueryHandler<GetLeaveTypeByRefIdQuery, LeaveTypeDto>
{
    public async ValueTask<LeaveTypeDto> Handle(GetLeaveTypeByRefIdQuery query, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(query);

        string refId = query.RefId.Trim();
        var dto = await dbContext.LeaveTypes
            .AsNoTracking()
            .Where(x => x.ReferenceId == refId)
            .Select(x => new LeaveTypeDto(
                x.ReferenceId,
                x.Code,
                x.Name,
                x.InternationalName,
                x.IsPaid,
                x.AllowFullDay,
                x.AllowHalfDay,
                x.AllowHour,
                x.CountWeeklyOffAsLeave,
                x.CountPublicHolidayAsLeave,
                x.RequiresAttachment,
                x.AllowNegativeBalance,
                x.IsCompOff,
                x.IsActive))
            .FirstOrDefaultAsync(cancellationToken)
            .ConfigureAwait(false);

        return dto ?? throw new NotFoundException($"Leave type '{refId}' was not found.");
    }
}

public sealed class SearchLeaveTypesQueryValidator : AbstractValidator<SearchLeaveTypesQuery>
{
    public SearchLeaveTypesQueryValidator()
    {
        RuleFor(x => x.PageNumber).GreaterThanOrEqualTo(1);
        RuleFor(x => x.PageSize).InclusiveBetween(1, 200);
    }
}

public sealed class SearchLeaveTypesQueryHandler(LeaveDbContext dbContext)
    : IQueryHandler<SearchLeaveTypesQuery, PagedResponse<LeaveTypeDto>>
{
    public async ValueTask<PagedResponse<LeaveTypeDto>> Handle(
        SearchLeaveTypesQuery query,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(query);

        IQueryable<LeaveType> q = dbContext.LeaveTypes.AsNoTracking();

        if (query.IsActive.HasValue)
        {
            q = q.Where(x => x.IsActive == query.IsActive.Value);
        }

        if (!string.IsNullOrWhiteSpace(query.Keyword))
        {
            string kw = query.Keyword.Trim();
            if (dbContext.Database.IsNpgsql())
            {
                string pattern = $"%{kw}%";
                q = q.Where(x => EF.Functions.ILike(x.Code, pattern) || EF.Functions.ILike(x.Name, pattern));
            }
            else
            {
                q = q.Where(x => x.Code.Contains(kw, StringComparison.OrdinalIgnoreCase) || x.Name.Contains(kw, StringComparison.OrdinalIgnoreCase));
            }
        }

        var projected = q
            .OrderBy(x => x.Code)
            .Select(x => new LeaveTypeDto(
                x.ReferenceId,
                x.Code,
                x.Name,
                x.InternationalName,
                x.IsPaid,
                x.AllowFullDay,
                x.AllowHalfDay,
                x.AllowHour,
                x.CountWeeklyOffAsLeave,
                x.CountPublicHolidayAsLeave,
                x.RequiresAttachment,
                x.AllowNegativeBalance,
                x.IsCompOff,
                x.IsActive));

        return await PagedResponseHelper.CreateAsync(projected, query.PageNumber, query.PageSize, cancellationToken).ConfigureAwait(false);
    }
}

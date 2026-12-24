using System.Net;
using FluentValidation;
using FSH.Framework.Core.Context;
using FSH.Framework.Core.Exceptions;
using Mediator;
using Microsoft.EntityFrameworkCore;
using Villsource.BuzMag.MasterData.Contracts.Constants;
using Villsource.BuzMag.MasterData.Contracts.v1.UnitsOfMeasure;
using Villsource.BuzMag.MasterData.Data;
using Villsource.BuzMag.MasterData.Domain.UnitsOfMeasure;
using Villsource.BuzMag.MasterData.Features.v1.Common;

namespace Villsource.BuzMag.MasterData.Features.v1.UnitsOfMeasure.Commands;

public sealed class CreateUnitOfMeasureCommandHandler(MasterDataDbContext dbContext) : ICommandHandler<CreateUnitOfMeasureCommand, string>
{
    public async ValueTask<string> Handle(CreateUnitOfMeasureCommand command, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(command);
        string code = command.Code.Trim().ToUpperInvariant();
        if (await dbContext.UnitsOfMeasure.AnyAsync(u => u.Code == code, cancellationToken).ConfigureAwait(false))
            throw new CustomException($"UoM code '{code}' already exists.", [], HttpStatusCode.Conflict);
        var e = UnitOfMeasure.Create(code, command.Name, command.InternationalName, command.Symbol, UomDimension.FromKey(command.Dimension), command.DecimalPlaces, RoundingMode.FromKey(command.RoundingMode), command.IsBaseUnit, command.SortOrder, false, command.IsActive);
        await dbContext.UnitsOfMeasure.AddAsync(e, cancellationToken).ConfigureAwait(false);
        await dbContext.SaveChangesAsync(cancellationToken).ConfigureAwait(false);
        return e.Code;
    }
}

public sealed class CreateUnitOfMeasureCommandValidator : AbstractValidator<CreateUnitOfMeasureCommand>
{
    public CreateUnitOfMeasureCommandValidator()
    {
        RuleFor(x => x.Code).NotEmpty().MaximumLength(20);
        RuleFor(x => x.Name).NotEmpty().MaximumLength(150);
        RuleFor(x => x.InternationalName).NotEmpty().MaximumLength(150);
        RuleFor(x => x.Symbol).NotEmpty().MaximumLength(20);
        RuleFor(x => x.Dimension).Must(UomDimension.IsValidKey);
        RuleFor(x => x.RoundingMode).Must(RoundingMode.IsValidKey);
        RuleFor(x => x.DecimalPlaces).InclusiveBetween(0, 6);
    }
}

public sealed class UpdateUnitOfMeasureCommandHandler(MasterDataDbContext dbContext) : ICommandHandler<UpdateUnitOfMeasureCommand, string>
{
    public async ValueTask<string> Handle(UpdateUnitOfMeasureCommand command, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(command);
        string code = command.Code.Trim().ToUpperInvariant();
        var e = await dbContext.UnitsOfMeasure.FirstOrDefaultAsync(u => u.Code == code, cancellationToken).ConfigureAwait(false)
            ?? throw new NotFoundException($"UoM '{code}' was not found.");
        e.Update(command.Name, command.InternationalName, command.Symbol, UomDimension.FromKey(command.Dimension), command.DecimalPlaces, RoundingMode.FromKey(command.RoundingMode), command.IsBaseUnit, command.SortOrder);
        await dbContext.SaveChangesAsync(cancellationToken).ConfigureAwait(false);
        return e.Code;
    }
}

public sealed class UpdateUnitOfMeasureCommandValidator : AbstractValidator<UpdateUnitOfMeasureCommand>
{
    public UpdateUnitOfMeasureCommandValidator()
    {
        RuleFor(x => x.Code).NotEmpty().MaximumLength(20);
        RuleFor(x => x.Name).NotEmpty().MaximumLength(150);
        RuleFor(x => x.InternationalName).NotEmpty().MaximumLength(150);
        RuleFor(x => x.Symbol).NotEmpty().MaximumLength(20);
        RuleFor(x => x.Dimension).Must(UomDimension.IsValidKey);
        RuleFor(x => x.RoundingMode).Must(RoundingMode.IsValidKey);
        RuleFor(x => x.DecimalPlaces).InclusiveBetween(0, 6);
    }
}

public sealed class ActivateUnitOfMeasureCommandHandler(MasterDataDbContext dbContext) : ICommandHandler<ActivateUnitOfMeasureCommand, string>
{
    public async ValueTask<string> Handle(ActivateUnitOfMeasureCommand command, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(command);
        string code = command.Code.Trim().ToUpperInvariant();
        var e = await dbContext.UnitsOfMeasure.FirstOrDefaultAsync(u => u.Code == code, cancellationToken).ConfigureAwait(false)
            ?? throw new NotFoundException($"UoM '{code}' was not found.");
        e.Activate();
        await dbContext.SaveChangesAsync(cancellationToken).ConfigureAwait(false);
        return e.Code;
    }
}

public sealed class ActivateUnitOfMeasureCommandValidator : AbstractValidator<ActivateUnitOfMeasureCommand>
{
    public ActivateUnitOfMeasureCommandValidator() => RuleFor(x => x.Code).NotEmpty().MaximumLength(20);
}

public sealed class DeactivateUnitOfMeasureCommandHandler(MasterDataDbContext dbContext) : ICommandHandler<DeactivateUnitOfMeasureCommand, string>
{
    public async ValueTask<string> Handle(DeactivateUnitOfMeasureCommand command, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(command);
        string code = command.Code.Trim().ToUpperInvariant();
        var e = await dbContext.UnitsOfMeasure.FirstOrDefaultAsync(u => u.Code == code, cancellationToken).ConfigureAwait(false)
            ?? throw new NotFoundException($"UoM '{code}' was not found.");
        e.Deactivate();
        await dbContext.SaveChangesAsync(cancellationToken).ConfigureAwait(false);
        return e.Code;
    }
}

public sealed class DeactivateUnitOfMeasureCommandValidator : AbstractValidator<DeactivateUnitOfMeasureCommand>
{
    public DeactivateUnitOfMeasureCommandValidator() => RuleFor(x => x.Code).NotEmpty().MaximumLength(20);
}

public sealed class DeleteUnitOfMeasureCommandHandler(
    MasterDataDbContext dbContext,
    ICurrentUser? currentUser = null) : ICommandHandler<DeleteUnitOfMeasureCommand, string>
{
    public async ValueTask<string> Handle(DeleteUnitOfMeasureCommand command, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(command);
        string code = command.Code.Trim().ToUpperInvariant();
        var e = await dbContext.UnitsOfMeasure.FirstOrDefaultAsync(u => u.Code == code, cancellationToken).ConfigureAwait(false)
            ?? throw new NotFoundException($"UoM '{code}' was not found.");

        bool hasConversions = await dbContext.UomConversions.AsNoTracking()
            .AnyAsync(c => c.FromUomId == e.Id || c.ToUomId == e.Id, cancellationToken)
            .ConfigureAwait(false);
        if (hasConversions)
        {
            throw new CustomException(
                $"Unit of measure '{e.Code}' is referenced by existing conversion rules and cannot be deleted. Deactivate it instead.",
                [],
                HttpStatusCode.Conflict);
        }

        e.Delete(MasterDataQueryHelpers.ResolveActor(currentUser));
        await dbContext.SaveChangesAsync(cancellationToken).ConfigureAwait(false);
        return e.Code;
    }
}

public sealed class DeleteUnitOfMeasureCommandValidator : AbstractValidator<DeleteUnitOfMeasureCommand>
{
    public DeleteUnitOfMeasureCommandValidator() => RuleFor(x => x.Code).NotEmpty().MaximumLength(20);
}

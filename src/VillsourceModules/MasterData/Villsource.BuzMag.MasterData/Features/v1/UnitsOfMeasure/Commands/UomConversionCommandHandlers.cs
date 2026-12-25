using System.Net;
using FluentValidation;
using FSH.Framework.Core.Context;
using FSH.Framework.Core.Exceptions;
using Mediator;
using Microsoft.EntityFrameworkCore;
using Villsource.BuzMag.MasterData.Contracts.v1.UnitsOfMeasure;
using Villsource.BuzMag.MasterData.Data;
using Villsource.BuzMag.MasterData.Domain.UnitsOfMeasure;
using Villsource.BuzMag.MasterData.Features.v1.Common;

namespace Villsource.BuzMag.MasterData.Features.v1.UnitsOfMeasure.Commands;

public sealed class CreateUomConversionCommandHandler(MasterDataDbContext dbContext) : ICommandHandler<CreateUomConversionCommand, string>
{
    public async ValueTask<string> Handle(CreateUomConversionCommand command, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(command);
        string from = command.FromUomCode.Trim().ToUpperInvariant();
        string to = command.ToUomCode.Trim().ToUpperInvariant();

        var uoms = await dbContext.UnitsOfMeasure.AsNoTracking()
            .Where(u => u.Code == from || u.Code == to)
            .Select(u => new { u.Id, u.Code })
            .ToListAsync(cancellationToken)
            .ConfigureAwait(false);

        var fromUom = uoms.FirstOrDefault(u => u.Code == from) ?? throw new NotFoundException($"UoM '{from}' was not found.");
        var toUom = uoms.FirstOrDefault(u => u.Code == to) ?? throw new NotFoundException($"UoM '{to}' was not found.");

        if (await dbContext.UomConversions.AnyAsync(c => c.FromUomId == fromUom.Id && c.ToUomId == toUom.Id, cancellationToken).ConfigureAwait(false))
            throw new CustomException($"Conversion '{from} -> {to}' already exists.", [], HttpStatusCode.Conflict);
        var e = UnitOfMeasureConversion.Create(fromUom.Id, toUom.Id, command.Factor, command.AllowInverse, command.Description, command.IsActive);
        await dbContext.UomConversions.AddAsync(e, cancellationToken).ConfigureAwait(false);
        await dbContext.SaveChangesAsync(cancellationToken).ConfigureAwait(false);
        return e.ReferenceId;
    }
}

public sealed class CreateUomConversionCommandValidator : AbstractValidator<CreateUomConversionCommand>
{
    public CreateUomConversionCommandValidator()
    {
        RuleFor(x => x.FromUomCode).NotEmpty().MaximumLength(20);
        RuleFor(x => x.ToUomCode).NotEmpty().MaximumLength(20);
        RuleFor(x => x).Must(x => !string.Equals(x.FromUomCode?.Trim(), x.ToUomCode?.Trim(), StringComparison.OrdinalIgnoreCase))
            .WithMessage("Source and target units of measure must differ.");
        RuleFor(x => x.Factor).GreaterThan(0m);
    }
}

public sealed class UpdateUomConversionCommandHandler(MasterDataDbContext dbContext) : ICommandHandler<UpdateUomConversionCommand, string>
{
    public async ValueTask<string> Handle(UpdateUomConversionCommand command, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(command);
        var e = await dbContext.UomConversions.FirstOrDefaultAsync(c => c.ReferenceId == command.RefId, cancellationToken).ConfigureAwait(false)
            ?? throw new NotFoundException($"UoM conversion '{command.RefId}' was not found.");
        e.Update(command.Factor, command.AllowInverse, command.Description);
        await dbContext.SaveChangesAsync(cancellationToken).ConfigureAwait(false);
        return e.ReferenceId;
    }
}

public sealed class UpdateUomConversionCommandValidator : AbstractValidator<UpdateUomConversionCommand>
{
    public UpdateUomConversionCommandValidator()
    {
        RuleFor(x => x.RefId).NotEmpty();
        RuleFor(x => x.Factor).GreaterThan(0m);
    }
}

public sealed class ActivateUomConversionCommandHandler(MasterDataDbContext dbContext) : ICommandHandler<ActivateUomConversionCommand, string>
{
    public async ValueTask<string> Handle(ActivateUomConversionCommand command, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(command);
        var e = await dbContext.UomConversions.FirstOrDefaultAsync(c => c.ReferenceId == command.RefId, cancellationToken).ConfigureAwait(false)
            ?? throw new NotFoundException($"UoM conversion '{command.RefId}' was not found.");
        e.Activate();
        await dbContext.SaveChangesAsync(cancellationToken).ConfigureAwait(false);
        return e.ReferenceId;
    }
}

public sealed class ActivateUomConversionCommandValidator : AbstractValidator<ActivateUomConversionCommand>
{
    public ActivateUomConversionCommandValidator() => RuleFor(x => x.RefId).NotEmpty();
}

public sealed class DeactivateUomConversionCommandHandler(MasterDataDbContext dbContext) : ICommandHandler<DeactivateUomConversionCommand, string>
{
    public async ValueTask<string> Handle(DeactivateUomConversionCommand command, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(command);
        var e = await dbContext.UomConversions.FirstOrDefaultAsync(c => c.ReferenceId == command.RefId, cancellationToken).ConfigureAwait(false)
            ?? throw new NotFoundException($"UoM conversion '{command.RefId}' was not found.");
        e.Deactivate();
        await dbContext.SaveChangesAsync(cancellationToken).ConfigureAwait(false);
        return e.ReferenceId;
    }
}

public sealed class DeactivateUomConversionCommandValidator : AbstractValidator<DeactivateUomConversionCommand>
{
    public DeactivateUomConversionCommandValidator() => RuleFor(x => x.RefId).NotEmpty();
}

public sealed class DeleteUomConversionCommandHandler(
    MasterDataDbContext dbContext,
    ICurrentUser? currentUser = null) : ICommandHandler<DeleteUomConversionCommand, string>
{
    public async ValueTask<string> Handle(DeleteUomConversionCommand command, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(command);
        var e = await dbContext.UomConversions.FirstOrDefaultAsync(c => c.ReferenceId == command.RefId, cancellationToken).ConfigureAwait(false)
            ?? throw new NotFoundException($"UoM conversion '{command.RefId}' was not found.");
        e.Delete(MasterDataQueryHelpers.ResolveActor(currentUser));
        await dbContext.SaveChangesAsync(cancellationToken).ConfigureAwait(false);
        return e.ReferenceId;
    }
}

public sealed class DeleteUomConversionCommandValidator : AbstractValidator<DeleteUomConversionCommand>
{
    public DeleteUomConversionCommandValidator() => RuleFor(x => x.RefId).NotEmpty();
}

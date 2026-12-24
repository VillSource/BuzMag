using System.Net;
using FluentValidation;
using FSH.Framework.Core.Context;
using FSH.Framework.Core.Exceptions;
using Mediator;
using Microsoft.EntityFrameworkCore;
using Villsource.BuzMag.MasterData.Contracts.Constants;
using Villsource.BuzMag.MasterData.Contracts.v1.TaxCodes;
using Villsource.BuzMag.MasterData.Data;
using Villsource.BuzMag.MasterData.Domain.TaxCodes;
using Villsource.BuzMag.MasterData.Features.v1.Common;

namespace Villsource.BuzMag.MasterData.Features.v1.TaxCodes.Commands;

public sealed class CreateTaxCodeCommandHandler(MasterDataDbContext dbContext) : ICommandHandler<CreateTaxCodeCommand, string>
{
    public async ValueTask<string> Handle(CreateTaxCodeCommand command, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(command);
        string code = command.Code.Trim().ToUpperInvariant();
        if (await dbContext.TaxCodes.AnyAsync(t => t.Code == code, cancellationToken).ConfigureAwait(false))
            throw new CustomException($"Tax code '{code}' already exists.", [], HttpStatusCode.Conflict);
        if (command.IsDefault)
        {
            foreach (var cur in await dbContext.TaxCodes.Where(t => t.IsDefault).ToListAsync(cancellationToken).ConfigureAwait(false))
                cur.SetDefault(false);
        }

        var e = TaxCode.Create(code, command.Name, command.InternationalName, TaxType.FromKey(command.TaxType), command.Rate, command.IsInclusive, command.IsRecoverable, RoundingMode.FromKey(command.RoundingMode), command.EffectiveFrom, command.EffectiveTo, command.SalesGlAccountCode, command.PurchaseGlAccountCode, command.IsDefault, command.SortOrder, false, command.IsActive);
        await dbContext.TaxCodes.AddAsync(e, cancellationToken).ConfigureAwait(false);
        await dbContext.SaveChangesAsync(cancellationToken).ConfigureAwait(false);
        return e.Code;
    }
}

public sealed class CreateTaxCodeCommandValidator : AbstractValidator<CreateTaxCodeCommand>
{
    public CreateTaxCodeCommandValidator()
    {
        RuleFor(x => x.Code).NotEmpty().MaximumLength(30);
        RuleFor(x => x.Name).NotEmpty().MaximumLength(200);
        RuleFor(x => x.InternationalName).NotEmpty().MaximumLength(200);
        RuleFor(x => x.TaxType).Must(TaxType.IsValidKey);
        RuleFor(x => x.RoundingMode).Must(RoundingMode.IsValidKey);
        RuleFor(x => x.Rate).InclusiveBetween(0m, 100m);
        RuleFor(x => x.EffectiveTo).GreaterThanOrEqualTo(x => x.EffectiveFrom)
            .When(x => x.EffectiveFrom.HasValue && x.EffectiveTo.HasValue);
        RuleFor(x => x).Must(x => !x.IsInclusive || !TaxType.IsValidKey(x.TaxType) || TaxType.FromKey(x.TaxType).AllowsInclusive)
            .WithMessage("Tax-inclusive pricing is not allowed for the selected tax type.");
        RuleFor(x => x).Must(x => !x.IsDefault || x.IsActive)
            .WithMessage("Cannot create an inactive tax code as default.");
    }
}

public sealed class UpdateTaxCodeCommandHandler(MasterDataDbContext dbContext) : ICommandHandler<UpdateTaxCodeCommand, string>
{
    public async ValueTask<string> Handle(UpdateTaxCodeCommand command, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(command);
        string code = command.Code.Trim().ToUpperInvariant();
        var e = await dbContext.TaxCodes.FirstOrDefaultAsync(t => t.Code == code, cancellationToken).ConfigureAwait(false)
            ?? throw new NotFoundException($"Tax code '{code}' was not found.");
        e.Update(command.Name, command.InternationalName, TaxType.FromKey(command.TaxType), command.Rate, command.IsInclusive, command.IsRecoverable, RoundingMode.FromKey(command.RoundingMode), command.EffectiveFrom, command.EffectiveTo, command.SalesGlAccountCode, command.PurchaseGlAccountCode, command.SortOrder);
        await dbContext.SaveChangesAsync(cancellationToken).ConfigureAwait(false);
        return e.Code;
    }
}

public sealed class UpdateTaxCodeCommandValidator : AbstractValidator<UpdateTaxCodeCommand>
{
    public UpdateTaxCodeCommandValidator()
    {
        RuleFor(x => x.Code).NotEmpty().MaximumLength(30);
        RuleFor(x => x.Name).NotEmpty().MaximumLength(200);
        RuleFor(x => x.InternationalName).NotEmpty().MaximumLength(200);
        RuleFor(x => x.TaxType).Must(TaxType.IsValidKey);
        RuleFor(x => x.RoundingMode).Must(RoundingMode.IsValidKey);
        RuleFor(x => x.Rate).InclusiveBetween(0m, 100m);
        RuleFor(x => x.EffectiveTo).GreaterThanOrEqualTo(x => x.EffectiveFrom)
            .When(x => x.EffectiveFrom.HasValue && x.EffectiveTo.HasValue);
        RuleFor(x => x).Must(x => !x.IsInclusive || !TaxType.IsValidKey(x.TaxType) || TaxType.FromKey(x.TaxType).AllowsInclusive)
            .WithMessage("Tax-inclusive pricing is not allowed for the selected tax type.");
    }
}

public sealed class SetDefaultTaxCodeCommandHandler(MasterDataDbContext dbContext) : ICommandHandler<SetDefaultTaxCodeCommand, string>
{
    public async ValueTask<string> Handle(SetDefaultTaxCodeCommand command, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(command);
        string code = command.Code.Trim().ToUpperInvariant();
        var e = await dbContext.TaxCodes.FirstOrDefaultAsync(t => t.Code == code, cancellationToken).ConfigureAwait(false)
            ?? throw new NotFoundException($"Tax code '{code}' was not found.");
        if (!e.IsActive)
        {
            throw new InvalidOperationException("Cannot set an inactive tax code as default.");
        }

        foreach (var cur in await dbContext.TaxCodes.Where(t => t.IsDefault).ToListAsync(cancellationToken).ConfigureAwait(false))
            cur.SetDefault(false);
        e.SetDefault(true);
        await dbContext.SaveChangesAsync(cancellationToken).ConfigureAwait(false);
        return e.Code;
    }
}

public sealed class SetDefaultTaxCodeCommandValidator : AbstractValidator<SetDefaultTaxCodeCommand>
{
    public SetDefaultTaxCodeCommandValidator() => RuleFor(x => x.Code).NotEmpty().MaximumLength(30);
}

public sealed class ActivateTaxCodeCommandHandler(MasterDataDbContext dbContext) : ICommandHandler<ActivateTaxCodeCommand, string>
{
    public async ValueTask<string> Handle(ActivateTaxCodeCommand command, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(command);
        string code = command.Code.Trim().ToUpperInvariant();
        var e = await dbContext.TaxCodes.FirstOrDefaultAsync(t => t.Code == code, cancellationToken).ConfigureAwait(false)
            ?? throw new NotFoundException($"Tax code '{code}' was not found.");
        e.Activate();
        await dbContext.SaveChangesAsync(cancellationToken).ConfigureAwait(false);
        return e.Code;
    }
}

public sealed class ActivateTaxCodeCommandValidator : AbstractValidator<ActivateTaxCodeCommand>
{
    public ActivateTaxCodeCommandValidator() => RuleFor(x => x.Code).NotEmpty().MaximumLength(30);
}

public sealed class DeactivateTaxCodeCommandHandler(MasterDataDbContext dbContext) : ICommandHandler<DeactivateTaxCodeCommand, string>
{
    public async ValueTask<string> Handle(DeactivateTaxCodeCommand command, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(command);
        string code = command.Code.Trim().ToUpperInvariant();
        var e = await dbContext.TaxCodes.FirstOrDefaultAsync(t => t.Code == code, cancellationToken).ConfigureAwait(false)
            ?? throw new NotFoundException($"Tax code '{code}' was not found.");
        e.Deactivate();
        await dbContext.SaveChangesAsync(cancellationToken).ConfigureAwait(false);
        return e.Code;
    }
}

public sealed class DeactivateTaxCodeCommandValidator : AbstractValidator<DeactivateTaxCodeCommand>
{
    public DeactivateTaxCodeCommandValidator() => RuleFor(x => x.Code).NotEmpty().MaximumLength(30);
}

public sealed class DeleteTaxCodeCommandHandler(
    MasterDataDbContext dbContext,
    ICurrentUser? currentUser = null) : ICommandHandler<DeleteTaxCodeCommand, string>
{
    public async ValueTask<string> Handle(DeleteTaxCodeCommand command, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(command);
        string code = command.Code.Trim().ToUpperInvariant();
        var e = await dbContext.TaxCodes.FirstOrDefaultAsync(t => t.Code == code, cancellationToken).ConfigureAwait(false)
            ?? throw new NotFoundException($"Tax code '{code}' was not found.");
        e.Delete(MasterDataQueryHelpers.ResolveActor(currentUser));
        await dbContext.SaveChangesAsync(cancellationToken).ConfigureAwait(false);
        return e.Code;
    }
}

public sealed class DeleteTaxCodeCommandValidator : AbstractValidator<DeleteTaxCodeCommand>
{
    public DeleteTaxCodeCommandValidator() => RuleFor(x => x.Code).NotEmpty().MaximumLength(30);
}

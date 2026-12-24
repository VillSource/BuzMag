using System.Net;
using FluentValidation;
using FSH.Framework.Core.Context;
using FSH.Framework.Core.Exceptions;
using Mediator;
using Microsoft.EntityFrameworkCore;
using Villsource.BuzMag.MasterData.Contracts.v1.PaymentTerms;
using Villsource.BuzMag.MasterData.Data;
using Villsource.BuzMag.MasterData.Domain.PaymentTerms;
using Villsource.BuzMag.MasterData.Features.v1.Common;

namespace Villsource.BuzMag.MasterData.Features.v1.PaymentTerms.Commands;

public sealed class CreatePaymentTermCommandHandler(MasterDataDbContext dbContext) : ICommandHandler<CreatePaymentTermCommand, string>
{
    public async ValueTask<string> Handle(CreatePaymentTermCommand command, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(command);
        string code = command.Code.Trim().ToUpperInvariant();
        if (await dbContext.PaymentTerms.AnyAsync(p => p.Code == code, cancellationToken).ConfigureAwait(false))
            throw new CustomException($"Payment term '{code}' already exists.", [], HttpStatusCode.Conflict);
        if (command.IsDefault)
        {
            foreach (var cur in await dbContext.PaymentTerms.Where(p => p.IsDefault).ToListAsync(cancellationToken).ConfigureAwait(false))
                cur.SetDefault(false);
        }

        var e = PaymentTerm.Create(code, command.Name, command.InternationalName, command.NetDays, command.EndOfMonth, command.CutoffDayOfMonth, command.DiscountPercent, command.DiscountDays, command.IsCashOnDelivery, command.IsDefault, command.SortOrder, false, command.IsActive);
        await dbContext.PaymentTerms.AddAsync(e, cancellationToken).ConfigureAwait(false);
        await dbContext.SaveChangesAsync(cancellationToken).ConfigureAwait(false);
        return e.Code;
    }
}

public sealed class CreatePaymentTermCommandValidator : AbstractValidator<CreatePaymentTermCommand>
{
    public CreatePaymentTermCommandValidator()
    {
        RuleFor(x => x.Code).NotEmpty().MaximumLength(30);
        RuleFor(x => x.Name).NotEmpty().MaximumLength(200);
        RuleFor(x => x.InternationalName).NotEmpty().MaximumLength(200);
        RuleFor(x => x.NetDays).GreaterThanOrEqualTo(0);
        RuleFor(x => x.CutoffDayOfMonth).InclusiveBetween(1, 31).When(x => x.CutoffDayOfMonth.HasValue);
        RuleFor(x => x.DiscountPercent).InclusiveBetween(0m, 100m);
        RuleFor(x => x.DiscountDays).GreaterThanOrEqualTo(0).LessThanOrEqualTo(x => x.NetDays);
        RuleFor(x => x).Must(x => !x.IsDefault || x.IsActive)
            .WithMessage("Cannot create an inactive payment term as default.");
    }
}

public sealed class UpdatePaymentTermCommandHandler(MasterDataDbContext dbContext) : ICommandHandler<UpdatePaymentTermCommand, string>
{
    public async ValueTask<string> Handle(UpdatePaymentTermCommand command, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(command);
        string code = command.Code.Trim().ToUpperInvariant();
        var e = await dbContext.PaymentTerms.FirstOrDefaultAsync(p => p.Code == code, cancellationToken).ConfigureAwait(false)
            ?? throw new NotFoundException($"Payment term '{code}' was not found.");
        e.Update(command.Name, command.InternationalName, command.NetDays, command.EndOfMonth, command.CutoffDayOfMonth, command.DiscountPercent, command.DiscountDays, command.IsCashOnDelivery, command.SortOrder);
        await dbContext.SaveChangesAsync(cancellationToken).ConfigureAwait(false);
        return e.Code;
    }
}

public sealed class UpdatePaymentTermCommandValidator : AbstractValidator<UpdatePaymentTermCommand>
{
    public UpdatePaymentTermCommandValidator()
    {
        RuleFor(x => x.Code).NotEmpty().MaximumLength(30);
        RuleFor(x => x.Name).NotEmpty().MaximumLength(200);
        RuleFor(x => x.InternationalName).NotEmpty().MaximumLength(200);
        RuleFor(x => x.NetDays).GreaterThanOrEqualTo(0);
        RuleFor(x => x.CutoffDayOfMonth).InclusiveBetween(1, 31).When(x => x.CutoffDayOfMonth.HasValue);
        RuleFor(x => x.DiscountPercent).InclusiveBetween(0m, 100m);
        RuleFor(x => x.DiscountDays).GreaterThanOrEqualTo(0).LessThanOrEqualTo(x => x.NetDays);
    }
}

public sealed class SetDefaultPaymentTermCommandHandler(MasterDataDbContext dbContext) : ICommandHandler<SetDefaultPaymentTermCommand, string>
{
    public async ValueTask<string> Handle(SetDefaultPaymentTermCommand command, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(command);
        string code = command.Code.Trim().ToUpperInvariant();
        var e = await dbContext.PaymentTerms.FirstOrDefaultAsync(p => p.Code == code, cancellationToken).ConfigureAwait(false)
            ?? throw new NotFoundException($"Payment term '{code}' was not found.");
        if (!e.IsActive)
        {
            throw new InvalidOperationException("Cannot set an inactive payment term as default.");
        }

        foreach (var cur in await dbContext.PaymentTerms.Where(p => p.IsDefault).ToListAsync(cancellationToken).ConfigureAwait(false))
            cur.SetDefault(false);
        e.SetDefault(true);
        await dbContext.SaveChangesAsync(cancellationToken).ConfigureAwait(false);
        return e.Code;
    }
}

public sealed class SetDefaultPaymentTermCommandValidator : AbstractValidator<SetDefaultPaymentTermCommand>
{
    public SetDefaultPaymentTermCommandValidator() => RuleFor(x => x.Code).NotEmpty().MaximumLength(30);
}

public sealed class ActivatePaymentTermCommandHandler(MasterDataDbContext dbContext) : ICommandHandler<ActivatePaymentTermCommand, string>
{
    public async ValueTask<string> Handle(ActivatePaymentTermCommand command, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(command);
        string code = command.Code.Trim().ToUpperInvariant();
        var e = await dbContext.PaymentTerms.FirstOrDefaultAsync(p => p.Code == code, cancellationToken).ConfigureAwait(false)
            ?? throw new NotFoundException($"Payment term '{code}' was not found.");
        e.Activate();
        await dbContext.SaveChangesAsync(cancellationToken).ConfigureAwait(false);
        return e.Code;
    }
}

public sealed class ActivatePaymentTermCommandValidator : AbstractValidator<ActivatePaymentTermCommand>
{
    public ActivatePaymentTermCommandValidator() => RuleFor(x => x.Code).NotEmpty().MaximumLength(30);
}

public sealed class DeactivatePaymentTermCommandHandler(MasterDataDbContext dbContext) : ICommandHandler<DeactivatePaymentTermCommand, string>
{
    public async ValueTask<string> Handle(DeactivatePaymentTermCommand command, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(command);
        string code = command.Code.Trim().ToUpperInvariant();
        var e = await dbContext.PaymentTerms.FirstOrDefaultAsync(p => p.Code == code, cancellationToken).ConfigureAwait(false)
            ?? throw new NotFoundException($"Payment term '{code}' was not found.");
        e.Deactivate();
        await dbContext.SaveChangesAsync(cancellationToken).ConfigureAwait(false);
        return e.Code;
    }
}

public sealed class DeactivatePaymentTermCommandValidator : AbstractValidator<DeactivatePaymentTermCommand>
{
    public DeactivatePaymentTermCommandValidator() => RuleFor(x => x.Code).NotEmpty().MaximumLength(30);
}

public sealed class DeletePaymentTermCommandHandler(
    MasterDataDbContext dbContext,
    ICurrentUser? currentUser = null) : ICommandHandler<DeletePaymentTermCommand, string>
{
    public async ValueTask<string> Handle(DeletePaymentTermCommand command, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(command);
        string code = command.Code.Trim().ToUpperInvariant();
        var e = await dbContext.PaymentTerms.FirstOrDefaultAsync(p => p.Code == code, cancellationToken).ConfigureAwait(false)
            ?? throw new NotFoundException($"Payment term '{code}' was not found.");
        e.Delete(MasterDataQueryHelpers.ResolveActor(currentUser));
        await dbContext.SaveChangesAsync(cancellationToken).ConfigureAwait(false);
        return e.Code;
    }
}

public sealed class DeletePaymentTermCommandValidator : AbstractValidator<DeletePaymentTermCommand>
{
    public DeletePaymentTermCommandValidator() => RuleFor(x => x.Code).NotEmpty().MaximumLength(30);
}

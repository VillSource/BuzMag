using System.Net;
using FluentValidation;
using FSH.Framework.Core.Context;
using FSH.Framework.Core.Exceptions;
using Mediator;
using Microsoft.EntityFrameworkCore;
using Villsource.BuzMag.MasterData.Contracts.Constants;
using Villsource.BuzMag.MasterData.Contracts.v1.PaymentMethods;
using Villsource.BuzMag.MasterData.Data;
using Villsource.BuzMag.MasterData.Domain.PaymentMethods;
using Villsource.BuzMag.MasterData.Features.v1.Common;

namespace Villsource.BuzMag.MasterData.Features.v1.PaymentMethods.Commands;

public sealed class CreatePaymentMethodCommandHandler(MasterDataDbContext dbContext) : ICommandHandler<CreatePaymentMethodCommand, string>
{
    public async ValueTask<string> Handle(CreatePaymentMethodCommand command, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(command);
        string code = command.Code.Trim().ToUpperInvariant();
        if (await dbContext.PaymentMethods.AnyAsync(p => p.Code == code, cancellationToken).ConfigureAwait(false))
            throw new CustomException($"Payment method '{code}' already exists.", [], HttpStatusCode.Conflict);
        if (command.IsDefault)
        {
            foreach (var cur in await dbContext.PaymentMethods.Where(p => p.IsDefault).ToListAsync(cancellationToken).ConfigureAwait(false))
                cur.SetDefault(false);
        }

        var e = PaymentMethod.Create(code, command.Name, command.InternationalName, PaymentMethodCategory.FromKey(command.Category), command.RequiresBankAccount, command.RequiresReferenceNumber, command.RequiresChequeDate, command.SurchargePercent, command.IsDefault, command.SortOrder, false, command.IsActive);
        await dbContext.PaymentMethods.AddAsync(e, cancellationToken).ConfigureAwait(false);
        await dbContext.SaveChangesAsync(cancellationToken).ConfigureAwait(false);
        return e.Code;
    }
}

public sealed class CreatePaymentMethodCommandValidator : AbstractValidator<CreatePaymentMethodCommand>
{
    public CreatePaymentMethodCommandValidator()
    {
        RuleFor(x => x.Code).NotEmpty().MaximumLength(30);
        RuleFor(x => x.Name).NotEmpty().MaximumLength(200);
        RuleFor(x => x.InternationalName).NotEmpty().MaximumLength(200);
        RuleFor(x => x.Category).Must(PaymentMethodCategory.IsValidKey);
        RuleFor(x => x.SurchargePercent).InclusiveBetween(0m, 100m);
        RuleFor(x => x).Must(x => !x.IsDefault || x.IsActive)
            .WithMessage("Cannot create an inactive payment method as default.");
    }
}

public sealed class UpdatePaymentMethodCommandHandler(MasterDataDbContext dbContext) : ICommandHandler<UpdatePaymentMethodCommand, string>
{
    public async ValueTask<string> Handle(UpdatePaymentMethodCommand command, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(command);
        string code = command.Code.Trim().ToUpperInvariant();
        var e = await dbContext.PaymentMethods.FirstOrDefaultAsync(p => p.Code == code, cancellationToken).ConfigureAwait(false)
            ?? throw new NotFoundException($"Payment method '{code}' was not found.");
        e.Update(command.Name, command.InternationalName, PaymentMethodCategory.FromKey(command.Category), command.RequiresBankAccount, command.RequiresReferenceNumber, command.RequiresChequeDate, command.SurchargePercent, command.SortOrder);
        await dbContext.SaveChangesAsync(cancellationToken).ConfigureAwait(false);
        return e.Code;
    }
}

public sealed class UpdatePaymentMethodCommandValidator : AbstractValidator<UpdatePaymentMethodCommand>
{
    public UpdatePaymentMethodCommandValidator()
    {
        RuleFor(x => x.Code).NotEmpty().MaximumLength(30);
        RuleFor(x => x.Name).NotEmpty().MaximumLength(200);
        RuleFor(x => x.InternationalName).NotEmpty().MaximumLength(200);
        RuleFor(x => x.Category).Must(PaymentMethodCategory.IsValidKey);
        RuleFor(x => x.SurchargePercent).InclusiveBetween(0m, 100m);
    }
}

public sealed class SetDefaultPaymentMethodCommandHandler(MasterDataDbContext dbContext) : ICommandHandler<SetDefaultPaymentMethodCommand, string>
{
    public async ValueTask<string> Handle(SetDefaultPaymentMethodCommand command, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(command);
        string code = command.Code.Trim().ToUpperInvariant();
        var e = await dbContext.PaymentMethods.FirstOrDefaultAsync(p => p.Code == code, cancellationToken).ConfigureAwait(false)
            ?? throw new NotFoundException($"Payment method '{code}' was not found.");
        if (!e.IsActive)
        {
            throw new InvalidOperationException("Cannot set an inactive payment method as default.");
        }

        foreach (var cur in await dbContext.PaymentMethods.Where(p => p.IsDefault).ToListAsync(cancellationToken).ConfigureAwait(false))
            cur.SetDefault(false);
        e.SetDefault(true);
        await dbContext.SaveChangesAsync(cancellationToken).ConfigureAwait(false);
        return e.Code;
    }
}

public sealed class SetDefaultPaymentMethodCommandValidator : AbstractValidator<SetDefaultPaymentMethodCommand>
{
    public SetDefaultPaymentMethodCommandValidator() => RuleFor(x => x.Code).NotEmpty().MaximumLength(30);
}

public sealed class ActivatePaymentMethodCommandHandler(MasterDataDbContext dbContext) : ICommandHandler<ActivatePaymentMethodCommand, string>
{
    public async ValueTask<string> Handle(ActivatePaymentMethodCommand command, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(command);
        string code = command.Code.Trim().ToUpperInvariant();
        var e = await dbContext.PaymentMethods.FirstOrDefaultAsync(p => p.Code == code, cancellationToken).ConfigureAwait(false)
            ?? throw new NotFoundException($"Payment method '{code}' was not found.");
        e.Activate();
        await dbContext.SaveChangesAsync(cancellationToken).ConfigureAwait(false);
        return e.Code;
    }
}

public sealed class ActivatePaymentMethodCommandValidator : AbstractValidator<ActivatePaymentMethodCommand>
{
    public ActivatePaymentMethodCommandValidator() => RuleFor(x => x.Code).NotEmpty().MaximumLength(30);
}

public sealed class DeactivatePaymentMethodCommandHandler(MasterDataDbContext dbContext) : ICommandHandler<DeactivatePaymentMethodCommand, string>
{
    public async ValueTask<string> Handle(DeactivatePaymentMethodCommand command, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(command);
        string code = command.Code.Trim().ToUpperInvariant();
        var e = await dbContext.PaymentMethods.FirstOrDefaultAsync(p => p.Code == code, cancellationToken).ConfigureAwait(false)
            ?? throw new NotFoundException($"Payment method '{code}' was not found.");
        e.Deactivate();
        await dbContext.SaveChangesAsync(cancellationToken).ConfigureAwait(false);
        return e.Code;
    }
}

public sealed class DeactivatePaymentMethodCommandValidator : AbstractValidator<DeactivatePaymentMethodCommand>
{
    public DeactivatePaymentMethodCommandValidator() => RuleFor(x => x.Code).NotEmpty().MaximumLength(30);
}

public sealed class DeletePaymentMethodCommandHandler(
    MasterDataDbContext dbContext,
    ICurrentUser? currentUser = null) : ICommandHandler<DeletePaymentMethodCommand, string>
{
    public async ValueTask<string> Handle(DeletePaymentMethodCommand command, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(command);
        string code = command.Code.Trim().ToUpperInvariant();
        var e = await dbContext.PaymentMethods.FirstOrDefaultAsync(p => p.Code == code, cancellationToken).ConfigureAwait(false)
            ?? throw new NotFoundException($"Payment method '{code}' was not found.");
        e.Delete(MasterDataQueryHelpers.ResolveActor(currentUser));
        await dbContext.SaveChangesAsync(cancellationToken).ConfigureAwait(false);
        return e.Code;
    }
}

public sealed class DeletePaymentMethodCommandValidator : AbstractValidator<DeletePaymentMethodCommand>
{
    public DeletePaymentMethodCommandValidator() => RuleFor(x => x.Code).NotEmpty().MaximumLength(30);
}

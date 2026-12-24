using System.Net;
using FluentValidation;
using FSH.Framework.Core.Context;
using FSH.Framework.Core.Exceptions;
using Mediator;
using Microsoft.EntityFrameworkCore;
using Villsource.BuzMag.MasterData.Contracts.Constants;
using Villsource.BuzMag.MasterData.Contracts.v1.ExchangeRates;
using Villsource.BuzMag.MasterData.Data;
using Villsource.BuzMag.MasterData.Domain.ExchangeRates;
using Villsource.BuzMag.MasterData.Features.v1.Common;

namespace Villsource.BuzMag.MasterData.Features.v1.ExchangeRates.Commands;

public sealed class CreateExchangeRateCommandHandler(MasterDataDbContext dbContext)
    : ICommandHandler<CreateExchangeRateCommand, string>
{
    public async ValueTask<string> Handle(CreateExchangeRateCommand command, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(command);

        string baseCode = command.BaseCurrencyCode.Trim().ToUpperInvariant();
        string targetCode = command.TargetCurrencyCode.Trim().ToUpperInvariant();
        var rateType = ExchangeRateType.FromKey(command.RateType);

        var currencies = await dbContext.Currencies.AsNoTracking()
            .Where(c => c.Code == baseCode || c.Code == targetCode)
            .Select(c => new { c.Id, c.Code })
            .ToListAsync(cancellationToken)
            .ConfigureAwait(false);

        var baseCur = currencies.FirstOrDefault(c => c.Code == baseCode)
            ?? throw new NotFoundException($"Base currency '{baseCode}' was not found.");
        var targetCur = currencies.FirstOrDefault(c => c.Code == targetCode)
            ?? throw new NotFoundException($"Target currency '{targetCode}' was not found.");

        bool dup = await dbContext.ExchangeRates.AnyAsync(
            r => r.BaseCurrencyId == baseCur.Id && r.TargetCurrencyId == targetCur.Id
                 && r.RateType == rateType && r.EffectiveDate == command.EffectiveDate,
            cancellationToken).ConfigureAwait(false);
        if (dup)
        {
            throw new CustomException(
                $"Exchange rate {baseCode}->{targetCode} ({rateType.Key}) for {command.EffectiveDate:yyyy-MM-dd} already exists.",
                [],
                HttpStatusCode.Conflict);
        }

        var entity = ExchangeRate.Create(baseCur.Id, targetCur.Id, rateType, command.Rate, command.EffectiveDate, command.UnitMultiplier, command.ExpiryDate, command.Source, command.IsActive);
        await dbContext.ExchangeRates.AddAsync(entity, cancellationToken).ConfigureAwait(false);
        await dbContext.SaveChangesAsync(cancellationToken).ConfigureAwait(false);
        return entity.ReferenceId;
    }
}

public sealed class CreateExchangeRateCommandValidator : AbstractValidator<CreateExchangeRateCommand>
{
    public CreateExchangeRateCommandValidator()
    {
        RuleFor(x => x.BaseCurrencyCode).NotEmpty().MaximumLength(10);
        RuleFor(x => x.TargetCurrencyCode).NotEmpty().MaximumLength(10);
        RuleFor(x => x).Must(x => !string.Equals(x.BaseCurrencyCode?.Trim(), x.TargetCurrencyCode?.Trim(), StringComparison.OrdinalIgnoreCase))
            .WithMessage("Base and target currencies must differ.");
        RuleFor(x => x.RateType).Must(ExchangeRateType.IsValidKey);
        RuleFor(x => x.Rate).GreaterThan(0m);
        RuleFor(x => x.UnitMultiplier).GreaterThan(0);
        RuleFor(x => x.ExpiryDate).GreaterThanOrEqualTo(x => x.EffectiveDate)
            .When(x => x.ExpiryDate.HasValue);
    }
}

public sealed class BulkUpsertExchangeRatesCommandHandler(MasterDataDbContext dbContext)
    : ICommandHandler<BulkUpsertExchangeRatesCommand, int>
{
    public async ValueTask<int> Handle(BulkUpsertExchangeRatesCommand command, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(command);

        if (command.Rates.Count == 0)
        {
            return 0;
        }

        var neededCodes = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        foreach (var item in command.Rates)
        {
            neededCodes.Add(item.BaseCurrencyCode.Trim().ToUpperInvariant());
            neededCodes.Add(item.TargetCurrencyCode.Trim().ToUpperInvariant());
        }

        var currencies = await dbContext.Currencies.AsNoTracking()
            .Where(c => neededCodes.Contains(c.Code))
            .ToDictionaryAsync(c => c.Code, c => c.Id, StringComparer.OrdinalIgnoreCase, cancellationToken)
            .ConfigureAwait(false);

        var deduped = new Dictionary<(Guid BaseId, Guid TargetId, ExchangeRateType RateType, DateOnly EffectiveDate), UpsertExchangeRateItem>();
        foreach (var item in command.Rates)
        {
            string baseCode = item.BaseCurrencyCode.Trim().ToUpperInvariant();
            string targetCode = item.TargetCurrencyCode.Trim().ToUpperInvariant();
            if (!currencies.TryGetValue(baseCode, out var baseId))
                throw new NotFoundException($"Base currency '{baseCode}' was not found.");
            if (!currencies.TryGetValue(targetCode, out var targetId))
                throw new NotFoundException($"Target currency '{targetCode}' was not found.");
            if (baseId == targetId)
                throw new InvalidOperationException($"Base and target currencies must differ ('{baseCode}').");

            var rateType = ExchangeRateType.FromKey(item.RateType);
            deduped[(baseId, targetId, rateType, item.EffectiveDate)] = item;
        }

        var baseIds = deduped.Keys.Select(k => k.BaseId).Distinct().ToList();
        var targetIds = deduped.Keys.Select(k => k.TargetId).Distinct().ToList();
        var dates = deduped.Keys.Select(k => k.EffectiveDate).Distinct().ToList();

        var existingList = await dbContext.ExchangeRates
            .Where(r => baseIds.Contains(r.BaseCurrencyId)
                     && targetIds.Contains(r.TargetCurrencyId)
                     && dates.Contains(r.EffectiveDate))
            .ToListAsync(cancellationToken)
            .ConfigureAwait(false);

        var existingMap = existingList.ToDictionary(r => (r.BaseCurrencyId, r.TargetCurrencyId, r.RateType, r.EffectiveDate));

        foreach (var (key, item) in deduped)
        {
            if (existingMap.TryGetValue(key, out var existing))
            {
                existing.Update(item.Rate, item.UnitMultiplier, item.ExpiryDate, item.Source);
            }
            else
            {
                var created = ExchangeRate.Create(
                    key.BaseId,
                    key.TargetId,
                    key.RateType,
                    item.Rate,
                    key.EffectiveDate,
                    item.UnitMultiplier,
                    item.ExpiryDate,
                    item.Source);
                await dbContext.ExchangeRates.AddAsync(created, cancellationToken).ConfigureAwait(false);
            }
        }

        await dbContext.SaveChangesAsync(cancellationToken).ConfigureAwait(false);
        return deduped.Count;
    }
}

public sealed class BulkUpsertExchangeRatesCommandValidator : AbstractValidator<BulkUpsertExchangeRatesCommand>
{
    public BulkUpsertExchangeRatesCommandValidator()
    {
        RuleFor(x => x.Rates).NotEmpty();
        RuleForEach(x => x.Rates).ChildRules(r =>
        {
            r.RuleFor(i => i.BaseCurrencyCode).NotEmpty().MaximumLength(10);
            r.RuleFor(i => i.TargetCurrencyCode).NotEmpty().MaximumLength(10);
            r.RuleFor(i => i).Must(i => !string.Equals(i.BaseCurrencyCode?.Trim(), i.TargetCurrencyCode?.Trim(), StringComparison.OrdinalIgnoreCase))
                .WithMessage("Base and target currencies must differ.");
            r.RuleFor(i => i.RateType).Must(ExchangeRateType.IsValidKey);
            r.RuleFor(i => i.Rate).GreaterThan(0m);
            r.RuleFor(i => i.UnitMultiplier).GreaterThan(0);
            r.RuleFor(i => i.ExpiryDate).GreaterThanOrEqualTo(i => i.EffectiveDate)
                .When(i => i.ExpiryDate.HasValue);
        });
    }
}

public sealed class UpdateExchangeRateCommandHandler(MasterDataDbContext dbContext)
    : ICommandHandler<UpdateExchangeRateCommand, string>
{
    public async ValueTask<string> Handle(UpdateExchangeRateCommand command, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(command);
        var entity = await dbContext.ExchangeRates.FirstOrDefaultAsync(r => r.ReferenceId == command.RefId, cancellationToken).ConfigureAwait(false)
            ?? throw new NotFoundException($"ExchangeRate '{command.RefId}' was not found.");
        entity.Update(command.Rate, command.UnitMultiplier, command.ExpiryDate, command.Source);
        await dbContext.SaveChangesAsync(cancellationToken).ConfigureAwait(false);
        return entity.ReferenceId;
    }
}

public sealed class UpdateExchangeRateCommandValidator : AbstractValidator<UpdateExchangeRateCommand>
{
    public UpdateExchangeRateCommandValidator()
    {
        RuleFor(x => x.RefId).NotEmpty();
        RuleFor(x => x.Rate).GreaterThan(0m);
        RuleFor(x => x.UnitMultiplier).GreaterThan(0);
    }
}

public sealed class ActivateExchangeRateCommandHandler(MasterDataDbContext dbContext)
    : ICommandHandler<ActivateExchangeRateCommand, string>
{
    public async ValueTask<string> Handle(ActivateExchangeRateCommand command, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(command);
        var entity = await dbContext.ExchangeRates.FirstOrDefaultAsync(r => r.ReferenceId == command.RefId, cancellationToken).ConfigureAwait(false)
            ?? throw new NotFoundException($"ExchangeRate '{command.RefId}' was not found.");
        entity.Activate();
        await dbContext.SaveChangesAsync(cancellationToken).ConfigureAwait(false);
        return entity.ReferenceId;
    }
}

public sealed class ActivateExchangeRateCommandValidator : AbstractValidator<ActivateExchangeRateCommand>
{
    public ActivateExchangeRateCommandValidator() => RuleFor(x => x.RefId).NotEmpty();
}

public sealed class DeactivateExchangeRateCommandHandler(MasterDataDbContext dbContext)
    : ICommandHandler<DeactivateExchangeRateCommand, string>
{
    public async ValueTask<string> Handle(DeactivateExchangeRateCommand command, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(command);
        var entity = await dbContext.ExchangeRates.FirstOrDefaultAsync(r => r.ReferenceId == command.RefId, cancellationToken).ConfigureAwait(false)
            ?? throw new NotFoundException($"ExchangeRate '{command.RefId}' was not found.");
        entity.Deactivate();
        await dbContext.SaveChangesAsync(cancellationToken).ConfigureAwait(false);
        return entity.ReferenceId;
    }
}

public sealed class DeactivateExchangeRateCommandValidator : AbstractValidator<DeactivateExchangeRateCommand>
{
    public DeactivateExchangeRateCommandValidator() => RuleFor(x => x.RefId).NotEmpty();
}

public sealed class DeleteExchangeRateCommandHandler(
    MasterDataDbContext dbContext,
    ICurrentUser? currentUser = null)
    : ICommandHandler<DeleteExchangeRateCommand, string>
{
    public async ValueTask<string> Handle(DeleteExchangeRateCommand command, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(command);
        var entity = await dbContext.ExchangeRates.FirstOrDefaultAsync(r => r.ReferenceId == command.RefId, cancellationToken).ConfigureAwait(false)
            ?? throw new NotFoundException($"ExchangeRate '{command.RefId}' was not found.");
        entity.Delete(MasterDataQueryHelpers.ResolveActor(currentUser));
        await dbContext.SaveChangesAsync(cancellationToken).ConfigureAwait(false);
        return entity.ReferenceId;
    }
}

public sealed class DeleteExchangeRateCommandValidator : AbstractValidator<DeleteExchangeRateCommand>
{
    public DeleteExchangeRateCommandValidator() => RuleFor(x => x.RefId).NotEmpty();
}

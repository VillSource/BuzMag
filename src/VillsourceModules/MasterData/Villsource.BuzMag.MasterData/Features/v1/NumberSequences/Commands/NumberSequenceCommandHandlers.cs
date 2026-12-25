using System.Net;
using FluentValidation;
using FSH.Framework.Core.Context;
using FSH.Framework.Core.Exceptions;
using Mediator;
using Microsoft.EntityFrameworkCore;
using Villsource.BuzMag.MasterData.Contracts.Constants;
using Villsource.BuzMag.MasterData.Contracts.Dtos.NumberSequences;
using Villsource.BuzMag.MasterData.Contracts.Services;
using Villsource.BuzMag.MasterData.Contracts.v1.NumberSequences;
using Villsource.BuzMag.MasterData.Data;
using Villsource.BuzMag.MasterData.Domain.NumberSequences;
using Villsource.BuzMag.MasterData.Features.v1.Common;

namespace Villsource.BuzMag.MasterData.Features.v1.NumberSequences.Commands;

internal static class NumberSequenceDefaultHelper
{
    internal static async Task ClearOtherTenantDefaultsAsync(
        MasterDataDbContext dbContext,
        string documentTypeCode,
        Guid? excludeRuleId,
        CancellationToken cancellationToken)
    {
        var existingDefaults = await dbContext.NumberSequenceRules
            .Where(r => r.DocumentTypeCode == documentTypeCode
                     && r.IsDefaultForDocumentType
                     && r.LegalEntityRefId == null
                     && r.ScopeCode == null
                     && (!excludeRuleId.HasValue || r.Id != excludeRuleId.Value))
            .ToListAsync(cancellationToken)
            .ConfigureAwait(false);

        foreach (var existing in existingDefaults)
        {
            existing.ClearDefaultForDocumentType();
        }
    }
}

public sealed class CreateNumberSequenceRuleCommandHandler(MasterDataDbContext dbContext)
    : ICommandHandler<CreateNumberSequenceRuleCommand, string>
{
    public async ValueTask<string> Handle(CreateNumberSequenceRuleCommand command, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(command);
        string code = command.Code.Trim().ToUpperInvariant();
        if (await dbContext.NumberSequenceRules.AnyAsync(r => r.Code == code, cancellationToken).ConfigureAwait(false))
            throw new CustomException($"Number sequence rule '{code}' already exists.", [], HttpStatusCode.Conflict);

        string docType = command.DocumentTypeCode.Trim().ToUpperInvariant();
        if (command.IsDefaultForDocumentType
            && string.IsNullOrWhiteSpace(command.LegalEntityRefId)
            && string.IsNullOrWhiteSpace(command.ScopeCode))
        {
            await NumberSequenceDefaultHelper.ClearOtherTenantDefaultsAsync(dbContext, docType, null, cancellationToken)
                .ConfigureAwait(false);
        }

        var entity = NumberSequenceRule.Create(
            code: code,
            name: command.Name,
            internationalName: command.InternationalName,
            documentTypeCode: docType,
            formatTemplate: command.FormatTemplate,
            resetPolicy: SequenceResetPolicy.FromKey(command.ResetPolicy),
            legalEntityRefId: command.LegalEntityRefId,
            legalEntityCode: command.LegalEntityCode,
            scopeCode: command.ScopeCode,
            prefix: command.Prefix,
            suffix: command.Suffix,
            fiscalYearStartMonth: command.FiscalYearStartMonth,
            useFiscalCalendarForSubPeriods: command.UseFiscalCalendarForSubPeriods,
            resetDayOfWeek: command.ResetDayOfWeek,
            timeZoneId: command.TimeZoneId,
            startNumber: command.StartNumber,
            incrementBy: command.IncrementBy,
            paddingLength: command.PaddingLength,
            paddingChar: command.PaddingChar,
            maxNumber: command.MaxNumber,
            overflowPolicy: SequenceOverflowPolicy.FromKey(command.OverflowPolicy),
            separateCounterPerScope: command.SeparateCounterPerScope,
            allowBackdatedGeneration: command.AllowBackdatedGeneration,
            isDefaultForDocumentType: command.IsDefaultForDocumentType,
            validFrom: command.ValidFrom,
            validTo: command.ValidTo,
            isSystemSeeded: false,
            isActive: command.IsActive);

        await dbContext.NumberSequenceRules.AddAsync(entity, cancellationToken).ConfigureAwait(false);
        await dbContext.SaveChangesAsync(cancellationToken).ConfigureAwait(false);
        return entity.Code;
    }
}

public sealed class CreateNumberSequenceRuleCommandValidator : AbstractValidator<CreateNumberSequenceRuleCommand>
{
    public CreateNumberSequenceRuleCommandValidator()
    {
        RuleFor(x => x.Code).NotEmpty().MaximumLength(60);
        RuleFor(x => x.Name).NotEmpty().MaximumLength(200);
        RuleFor(x => x.InternationalName).NotEmpty().MaximumLength(200);
        RuleFor(x => x.DocumentTypeCode).NotEmpty().MaximumLength(30);
        RuleFor(x => x.FormatTemplate)
            .NotEmpty()
            .MaximumLength(200)
            .Must(t => SequenceFormatTemplateCompiler.TryValidateTemplate(t, out _))
            .WithMessage("FormatTemplate is invalid or missing a required {SEQ} / {SEQ:N} token.");
        RuleFor(x => x.ResetPolicy).Must(SequenceResetPolicy.IsValidKey)
            .WithMessage($"ResetPolicy must be one of: {SequenceResetPolicy.AllowedKeysDescription}.");
        RuleFor(x => x.OverflowPolicy).Must(SequenceOverflowPolicy.IsValidKey)
            .WithMessage($"OverflowPolicy must be one of: {SequenceOverflowPolicy.AllowedKeysDescription}.");
        RuleFor(x => x.FiscalYearStartMonth).InclusiveBetween(1, 12);
        RuleFor(x => x.ResetDayOfWeek).InclusiveBetween(0, 6);
        RuleFor(x => x.TimeZoneId)
            .NotEmpty()
            .MaximumLength(100)
            .Must(SequencePeriodCalculator.IsValidTimeZone)
            .WithMessage("TimeZoneId must be a valid IANA or system time zone identifier.");
        RuleFor(x => x.StartNumber).GreaterThanOrEqualTo(0);
        RuleFor(x => x.IncrementBy).GreaterThan(0);
        RuleFor(x => x.PaddingLength).InclusiveBetween(1, 16);
        RuleFor(x => x.PaddingChar).Length(1);
        RuleFor(x => x.MaxNumber).GreaterThanOrEqualTo(x => x.StartNumber)
            .When(x => x.MaxNumber.HasValue)
            .WithMessage("MaxNumber must be greater than or equal to StartNumber.");
        RuleFor(x => x.ValidTo).GreaterThanOrEqualTo(x => x.ValidFrom)
            .When(x => x.ValidFrom.HasValue && x.ValidTo.HasValue)
            .WithMessage("ValidTo must be greater than or equal to ValidFrom.");
    }
}

public sealed class UpdateNumberSequenceRuleCommandHandler(MasterDataDbContext dbContext)
    : ICommandHandler<UpdateNumberSequenceRuleCommand, string>
{
    public async ValueTask<string> Handle(UpdateNumberSequenceRuleCommand command, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(command);
        string code = command.Code.Trim().ToUpperInvariant();
        var entity = await dbContext.NumberSequenceRules
            .FirstOrDefaultAsync(r => r.Code == code, cancellationToken).ConfigureAwait(false)
            ?? throw new NotFoundException($"Number sequence rule '{code}' was not found.");

        if (command.IsDefaultForDocumentType
            && string.IsNullOrWhiteSpace(command.LegalEntityRefId)
            && string.IsNullOrWhiteSpace(command.ScopeCode))
        {
            await NumberSequenceDefaultHelper.ClearOtherTenantDefaultsAsync(dbContext, entity.DocumentTypeCode, entity.Id, cancellationToken)
                .ConfigureAwait(false);
        }

        entity.Update(
            name: command.Name,
            internationalName: command.InternationalName,
            formatTemplate: command.FormatTemplate,
            resetPolicy: SequenceResetPolicy.FromKey(command.ResetPolicy),
            legalEntityRefId: command.LegalEntityRefId,
            legalEntityCode: command.LegalEntityCode,
            scopeCode: command.ScopeCode,
            prefix: command.Prefix,
            suffix: command.Suffix,
            fiscalYearStartMonth: command.FiscalYearStartMonth,
            useFiscalCalendarForSubPeriods: command.UseFiscalCalendarForSubPeriods,
            resetDayOfWeek: command.ResetDayOfWeek,
            timeZoneId: command.TimeZoneId,
            startNumber: command.StartNumber,
            incrementBy: command.IncrementBy,
            paddingLength: command.PaddingLength,
            paddingChar: command.PaddingChar,
            maxNumber: command.MaxNumber,
            overflowPolicy: SequenceOverflowPolicy.FromKey(command.OverflowPolicy),
            separateCounterPerScope: command.SeparateCounterPerScope,
            allowBackdatedGeneration: command.AllowBackdatedGeneration,
            isDefaultForDocumentType: command.IsDefaultForDocumentType,
            validFrom: command.ValidFrom,
            validTo: command.ValidTo);

        await dbContext.SaveChangesAsync(cancellationToken).ConfigureAwait(false);
        return entity.Code;
    }
}

public sealed class UpdateNumberSequenceRuleCommandValidator : AbstractValidator<UpdateNumberSequenceRuleCommand>
{
    public UpdateNumberSequenceRuleCommandValidator()
    {
        RuleFor(x => x.Code).NotEmpty().MaximumLength(60);
        RuleFor(x => x.Name).NotEmpty().MaximumLength(200);
        RuleFor(x => x.InternationalName).NotEmpty().MaximumLength(200);
        RuleFor(x => x.FormatTemplate)
            .NotEmpty()
            .MaximumLength(200)
            .Must(t => SequenceFormatTemplateCompiler.TryValidateTemplate(t, out _))
            .WithMessage("FormatTemplate is invalid or missing a required {SEQ} / {SEQ:N} token.");
        RuleFor(x => x.ResetPolicy).Must(SequenceResetPolicy.IsValidKey);
        RuleFor(x => x.OverflowPolicy).Must(SequenceOverflowPolicy.IsValidKey);
        RuleFor(x => x.FiscalYearStartMonth).InclusiveBetween(1, 12);
        RuleFor(x => x.ResetDayOfWeek).InclusiveBetween(0, 6);
        RuleFor(x => x.TimeZoneId)
            .NotEmpty()
            .MaximumLength(100)
            .Must(SequencePeriodCalculator.IsValidTimeZone)
            .WithMessage("TimeZoneId must be a valid IANA or system time zone identifier.");
        RuleFor(x => x.StartNumber).GreaterThanOrEqualTo(0);
        RuleFor(x => x.IncrementBy).GreaterThan(0);
        RuleFor(x => x.PaddingLength).InclusiveBetween(1, 16);
        RuleFor(x => x.PaddingChar).Length(1);
        RuleFor(x => x.MaxNumber).GreaterThanOrEqualTo(x => x.StartNumber)
            .When(x => x.MaxNumber.HasValue)
            .WithMessage("MaxNumber must be greater than or equal to StartNumber.");
        RuleFor(x => x.ValidTo).GreaterThanOrEqualTo(x => x.ValidFrom)
            .When(x => x.ValidFrom.HasValue && x.ValidTo.HasValue)
            .WithMessage("ValidTo must be greater than or equal to ValidFrom.");
    }
}

public sealed class ActivateNumberSequenceRuleCommandHandler(MasterDataDbContext dbContext)
    : ICommandHandler<ActivateNumberSequenceRuleCommand, string>
{
    public async ValueTask<string> Handle(ActivateNumberSequenceRuleCommand command, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(command);
        string code = command.Code.Trim().ToUpperInvariant();
        var entity = await dbContext.NumberSequenceRules.FirstOrDefaultAsync(r => r.Code == code, cancellationToken).ConfigureAwait(false)
            ?? throw new NotFoundException($"Number sequence rule '{code}' was not found.");
        entity.Activate();
        await dbContext.SaveChangesAsync(cancellationToken).ConfigureAwait(false);
        return entity.Code;
    }
}

public sealed class ActivateNumberSequenceRuleCommandValidator : AbstractValidator<ActivateNumberSequenceRuleCommand>
{
    public ActivateNumberSequenceRuleCommandValidator() => RuleFor(x => x.Code).NotEmpty().MaximumLength(60);
}

public sealed class DeactivateNumberSequenceRuleCommandHandler(MasterDataDbContext dbContext)
    : ICommandHandler<DeactivateNumberSequenceRuleCommand, string>
{
    public async ValueTask<string> Handle(DeactivateNumberSequenceRuleCommand command, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(command);
        string code = command.Code.Trim().ToUpperInvariant();
        var entity = await dbContext.NumberSequenceRules.FirstOrDefaultAsync(r => r.Code == code, cancellationToken).ConfigureAwait(false)
            ?? throw new NotFoundException($"Number sequence rule '{code}' was not found.");
        entity.Deactivate();
        await dbContext.SaveChangesAsync(cancellationToken).ConfigureAwait(false);
        return entity.Code;
    }
}

public sealed class DeactivateNumberSequenceRuleCommandValidator : AbstractValidator<DeactivateNumberSequenceRuleCommand>
{
    public DeactivateNumberSequenceRuleCommandValidator() => RuleFor(x => x.Code).NotEmpty().MaximumLength(60);
}

public sealed class DeleteNumberSequenceRuleCommandHandler(
    MasterDataDbContext dbContext,
    ICurrentUser? currentUser = null)
    : ICommandHandler<DeleteNumberSequenceRuleCommand, string>
{
    public async ValueTask<string> Handle(DeleteNumberSequenceRuleCommand command, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(command);
        string code = command.Code.Trim().ToUpperInvariant();
        var entity = await dbContext.NumberSequenceRules.FirstOrDefaultAsync(r => r.Code == code, cancellationToken).ConfigureAwait(false)
            ?? throw new NotFoundException($"Number sequence rule '{code}' was not found.");
        entity.Delete(MasterDataQueryHelpers.ResolveActor(currentUser));
        await dbContext.SaveChangesAsync(cancellationToken).ConfigureAwait(false);
        return entity.Code;
    }
}

public sealed class DeleteNumberSequenceRuleCommandValidator : AbstractValidator<DeleteNumberSequenceRuleCommand>
{
    public DeleteNumberSequenceRuleCommandValidator() => RuleFor(x => x.Code).NotEmpty().MaximumLength(60);
}

public sealed class SeedNumberSequenceCounterCommandHandler(MasterDataDbContext dbContext)
    : ICommandHandler<SeedNumberSequenceCounterCommand, NumberSequenceCounterDto>
{
    public async ValueTask<NumberSequenceCounterDto> Handle(SeedNumberSequenceCounterCommand command, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(command);
        string ruleCode = command.RuleCode.Trim().ToUpperInvariant();
        var rule = await dbContext.NumberSequenceRules.AsNoTracking()
            .FirstOrDefaultAsync(r => r.Code == ruleCode, cancellationToken).ConfigureAwait(false)
            ?? throw new NotFoundException($"Number sequence rule '{ruleCode}' was not found.");

        string scopeBucket = command.ScopeBucketKey.Trim();
        string periodBucket = command.PeriodBucketKey.Trim();
        var nowUtc = TimeProvider.System.GetUtcNow();

        var counter = await dbContext.NumberSequenceCounters
            .FirstOrDefaultAsync(c => c.RuleId == rule.Id && c.ScopeBucketKey == scopeBucket && c.PeriodBucketKey == periodBucket, cancellationToken)
            .ConfigureAwait(false);

        if (counter is null)
        {
            counter = NumberSequenceCounter.Create(rule.Id, scopeBucket, periodBucket, command.LastValue, 0, nowUtc);
            await dbContext.NumberSequenceCounters.AddAsync(counter, cancellationToken).ConfigureAwait(false);
        }
        else
        {
            counter.SetLastValue(command.LastValue, nowUtc);
        }

        await dbContext.SaveChangesAsync(cancellationToken).ConfigureAwait(false);
        return new NumberSequenceCounterDto(
            counter.ReferenceId, rule.Code, counter.ScopeBucketKey, counter.PeriodBucketKey,
            counter.LastValue, counter.AllocatedCount, counter.LastFormattedNumber, counter.LastGeneratedOnUtc);
    }
}

public sealed class SeedNumberSequenceCounterCommandValidator : AbstractValidator<SeedNumberSequenceCounterCommand>
{
    public SeedNumberSequenceCounterCommandValidator()
    {
        RuleFor(x => x.RuleCode).NotEmpty().MaximumLength(60);
        RuleFor(x => x.ScopeBucketKey).NotEmpty().MaximumLength(150);
        RuleFor(x => x.PeriodBucketKey).NotEmpty().MaximumLength(50);
        RuleFor(x => x.LastValue).GreaterThanOrEqualTo(0);
    }
}

public sealed class GenerateDocumentNumberCommandHandler(INumberSequenceGeneratorService generator)
    : ICommandHandler<GenerateDocumentNumberCommand, GeneratedDocumentNumberDto>
{
    public ValueTask<GeneratedDocumentNumberDto> Handle(GenerateDocumentNumberCommand command, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(command);
        return generator.GenerateNextAsync(
            new NumberGenerationRequest(command.DocumentTypeCode, command.ReferenceTimestamp, command.LegalEntityRefId, command.LegalEntityCode, command.ScopeCode, command.SequenceRuleCode),
            cancellationToken);
    }
}

public sealed class GenerateDocumentNumberCommandValidator : AbstractValidator<GenerateDocumentNumberCommand>
{
    public GenerateDocumentNumberCommandValidator() => RuleFor(x => x.DocumentTypeCode).NotEmpty().MaximumLength(30);
}

public sealed class GenerateDocumentNumberBatchCommandHandler(INumberSequenceGeneratorService generator)
    : ICommandHandler<GenerateDocumentNumberBatchCommand, IReadOnlyList<GeneratedDocumentNumberDto>>
{
    public ValueTask<IReadOnlyList<GeneratedDocumentNumberDto>> Handle(GenerateDocumentNumberBatchCommand command, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(command);
        return generator.GenerateBatchAsync(
            new NumberBatchGenerationRequest(command.DocumentTypeCode, command.Count, command.ReferenceTimestamp, command.LegalEntityRefId, command.LegalEntityCode, command.ScopeCode, command.SequenceRuleCode),
            cancellationToken);
    }
}

public sealed class GenerateDocumentNumberBatchCommandValidator : AbstractValidator<GenerateDocumentNumberBatchCommand>
{
    public GenerateDocumentNumberBatchCommandValidator()
    {
        RuleFor(x => x.DocumentTypeCode).NotEmpty().MaximumLength(30);
        RuleFor(x => x.Count).InclusiveBetween(1, 1000);
    }
}

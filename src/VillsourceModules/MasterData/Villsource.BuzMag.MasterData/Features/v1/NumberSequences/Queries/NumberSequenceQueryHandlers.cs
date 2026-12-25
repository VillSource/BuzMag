using FluentValidation;
using FSH.Framework.Core.Exceptions;
using FSH.Framework.Shared.Persistence;
using Mediator;
using Microsoft.EntityFrameworkCore;
using Villsource.BuzMag.MasterData.Contracts.Constants;
using Villsource.BuzMag.MasterData.Contracts.Dtos.NumberSequences;
using Villsource.BuzMag.MasterData.Contracts.Services;
using Villsource.BuzMag.MasterData.Contracts.v1.NumberSequences;
using Villsource.BuzMag.MasterData.Data;
using Villsource.BuzMag.MasterData.Domain.NumberSequences;
using Villsource.BuzMag.MasterData.Features.v1.Common;

namespace Villsource.BuzMag.MasterData.Features.v1.NumberSequences.Queries;

internal static class NumberSequenceMappings
{
    internal static readonly SortColumnMap<NumberSequenceRule> SortMap = new SortColumnMap<NumberSequenceRule>()
        .Add("code", r => r.Code)
        .Add("name", r => r.Name)
        .Add("internationalName", r => r.InternationalName)
        .Add("documentTypeCode", r => r.DocumentTypeCode)
        .Add("resetPolicy", r => r.ResetPolicy)
        .Add("isDefaultForDocumentType", r => r.IsDefaultForDocumentType)
        .Add("isActive", r => r.IsActive);

    internal static NumberSequenceRuleDto ToDto(NumberSequenceRule r) => new(
        r.Code, r.Name, r.InternationalName, r.DocumentTypeCode,
        r.LegalEntityRefId, r.LegalEntityCode, r.ScopeCode, r.Prefix, r.Suffix,
        r.FormatTemplate, r.ResetPolicy.Key, r.FiscalYearStartMonth, r.UseFiscalCalendarForSubPeriods,
        r.ResetDayOfWeek, r.TimeZoneId, r.StartNumber, r.IncrementBy, r.PaddingLength,
        r.PaddingChar, r.MaxNumber, r.OverflowPolicy.Key, r.SeparateCounterPerScope,
        r.AllowBackdatedGeneration, r.IsDefaultForDocumentType, r.ValidFrom, r.ValidTo,
        r.IsSystemSeeded, r.IsActive);
}

public sealed class PreviewNumberSequenceQueryHandler(INumberSequenceGeneratorService generator)
    : IQueryHandler<PreviewNumberSequenceQuery, NumberSequencePreviewDto>
{
    public ValueTask<NumberSequencePreviewDto> Handle(PreviewNumberSequenceQuery query, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(query);
        return generator.PreviewAsync(
            new NumberSequencePreviewRequest(
                query.DocumentTypeCode, query.FormatTemplate, query.ResetPolicy, query.FiscalYearStartMonth,
                query.UseFiscalCalendarForSubPeriods, query.ResetDayOfWeek, query.TimeZoneId, query.Prefix,
                query.Suffix, query.StartNumber, query.PaddingLength, query.PaddingChar, query.ReferenceTimestamp,
                query.LegalEntityRefId, query.LegalEntityCode, query.ScopeCode, query.SequenceRuleCode, query.SampleSequenceNumber),
            cancellationToken);
    }
}

public sealed class PreviewNumberSequenceQueryValidator : AbstractValidator<PreviewNumberSequenceQuery>
{
    public PreviewNumberSequenceQueryValidator()
    {
        RuleFor(x => x.DocumentTypeCode).NotEmpty().MaximumLength(30);
        RuleFor(x => x.FormatTemplate)
            .MaximumLength(200)
            .Must(t => SequenceFormatTemplateCompiler.TryValidateTemplate(t, out _))
            .When(x => !string.IsNullOrWhiteSpace(x.FormatTemplate))
            .WithMessage("FormatTemplate is invalid or missing a required {SEQ} / {SEQ:N} token.");
        RuleFor(x => x.ResetPolicy).Must(SequenceResetPolicy.IsValidKey!)
            .When(x => !string.IsNullOrWhiteSpace(x.ResetPolicy));
        RuleFor(x => x.TimeZoneId).Must(SequencePeriodCalculator.IsValidTimeZone)
            .When(x => !string.IsNullOrWhiteSpace(x.TimeZoneId))
            .WithMessage("TimeZoneId must be a valid IANA or system time zone identifier.");
        RuleFor(x => x.FiscalYearStartMonth).InclusiveBetween(1, 12).When(x => x.FiscalYearStartMonth.HasValue);
        RuleFor(x => x.ResetDayOfWeek).InclusiveBetween(0, 6).When(x => x.ResetDayOfWeek.HasValue);
        RuleFor(x => x.PaddingLength).InclusiveBetween(1, 16).When(x => x.PaddingLength.HasValue);
        RuleFor(x => x.PaddingChar).Length(1).When(x => !string.IsNullOrEmpty(x.PaddingChar));
    }
}

public sealed class GetNumberSequenceRuleByCodeQueryHandler(MasterDataDbContext dbContext)
    : IQueryHandler<GetNumberSequenceRuleByCodeQuery, NumberSequenceRuleDto>
{
    public async ValueTask<NumberSequenceRuleDto> Handle(GetNumberSequenceRuleByCodeQuery query, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(query);
        string code = query.Code.Trim().ToUpperInvariant();
        var e = await dbContext.NumberSequenceRules.AsNoTracking().FirstOrDefaultAsync(r => r.Code == code, cancellationToken).ConfigureAwait(false)
            ?? throw new NotFoundException($"Number sequence rule '{code}' was not found.");
        return NumberSequenceMappings.ToDto(e);
    }
}

public sealed class GetNumberSequenceCountersQueryHandler(MasterDataDbContext dbContext)
    : IQueryHandler<GetNumberSequenceCountersQuery, IReadOnlyList<NumberSequenceCounterDto>>
{
    public async ValueTask<IReadOnlyList<NumberSequenceCounterDto>> Handle(GetNumberSequenceCountersQuery query, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(query);
        string ruleCode = query.RuleCode.Trim().ToUpperInvariant();
        var rule = await dbContext.NumberSequenceRules.AsNoTracking()
            .Where(r => r.Code == ruleCode)
            .Select(r => new { r.Id, r.Code })
            .FirstOrDefaultAsync(cancellationToken).ConfigureAwait(false)
            ?? throw new NotFoundException($"Number sequence rule '{ruleCode}' was not found.");

        return await dbContext.NumberSequenceCounters.AsNoTracking()
            .Where(c => c.RuleId == rule.Id)
            .OrderByDescending(c => c.LastGeneratedOnUtc)
            .Select(c => new NumberSequenceCounterDto(
                c.ReferenceId,
                rule.Code,
                c.ScopeBucketKey,
                c.PeriodBucketKey,
                c.LastValue,
                c.AllocatedCount,
                c.LastFormattedNumber,
                c.LastGeneratedOnUtc))
            .ToListAsync(cancellationToken).ConfigureAwait(false);
    }
}

public sealed class SearchNumberSequenceRulesQueryHandler(MasterDataDbContext dbContext)
    : IQueryHandler<SearchNumberSequenceRulesQuery, PagedResponse<NumberSequenceRuleDto>>
{
    public async ValueTask<PagedResponse<NumberSequenceRuleDto>> Handle(SearchNumberSequenceRulesQuery query, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(query);
        var (page, size) = MasterDataQueryHelpers.NormalizePage(query.PageNumber, query.PageSize);
        var src = dbContext.NumberSequenceRules.AsNoTracking().AsQueryable();
        if (!string.IsNullOrWhiteSpace(query.DocumentTypeCode)) { string dt = query.DocumentTypeCode.Trim().ToUpperInvariant(); src = src.Where(r => r.DocumentTypeCode == dt); }
        if (!string.IsNullOrWhiteSpace(query.LegalEntityRefId)) src = src.Where(r => r.LegalEntityRefId == query.LegalEntityRefId);
        if (!string.IsNullOrWhiteSpace(query.ScopeCode)) { string sc = query.ScopeCode.Trim().ToUpperInvariant(); src = src.Where(r => r.ScopeCode == sc); }
        if (!string.IsNullOrWhiteSpace(query.ResetPolicy)) { var rp = SequenceResetPolicy.FromKey(query.ResetPolicy); src = src.Where(r => r.ResetPolicy == rp); }
        if (query.IsActive.HasValue) src = src.Where(r => r.IsActive == query.IsActive.Value);
        if (!string.IsNullOrWhiteSpace(query.Keyword))
        {
            string kw = query.Keyword.Trim();
            src = MasterDataQueryHelpers.UseILike(dbContext)
                ? src.Where(r => EF.Functions.ILike(r.Code, $"%{kw}%") || EF.Functions.ILike(r.Name, $"%{kw}%") || EF.Functions.ILike(r.DocumentTypeCode, $"%{kw}%"))
                : src.Where(r => r.Code.Contains(kw, StringComparison.OrdinalIgnoreCase) || r.Name.Contains(kw, StringComparison.OrdinalIgnoreCase) || r.DocumentTypeCode.Contains(kw, StringComparison.OrdinalIgnoreCase));
        }

        long total = await src.LongCountAsync(cancellationToken).ConfigureAwait(false);
        var ordered = NumberSequenceMappings.SortMap.Apply(
            src,
            query.Sort,
            s => s.OrderBy(r => r.DocumentTypeCode).ThenByDescending(r => r.IsDefaultForDocumentType).ThenBy(r => r.Code));

        var items = await ordered.Skip((page - 1) * size).Take(size).ToListAsync(cancellationToken).ConfigureAwait(false);
        return MasterDataQueryHelpers.BuildPagedResponse(items.Select(NumberSequenceMappings.ToDto).ToList(), page, size, total);
    }
}

public sealed class SearchNumberSequenceRulesQueryValidator : AbstractValidator<SearchNumberSequenceRulesQuery>
{
    public SearchNumberSequenceRulesQueryValidator()
    {
        RuleFor(x => x.PageNumber).GreaterThanOrEqualTo(1);
        RuleFor(x => x.PageSize).InclusiveBetween(1, 200);
        RuleFor(x => x.ResetPolicy).Must(SequenceResetPolicy.IsValidKey!)
            .When(x => !string.IsNullOrWhiteSpace(x.ResetPolicy));
    }
}

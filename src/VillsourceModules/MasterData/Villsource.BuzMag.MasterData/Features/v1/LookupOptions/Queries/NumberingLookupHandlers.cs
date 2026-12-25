using FluentValidation;
using FSH.Framework.Shared.Persistence;
using Mediator;
using Microsoft.EntityFrameworkCore;
using Villsource.BuzMag.MasterData.Contracts.Constants;
using Villsource.BuzMag.MasterData.Contracts.v1.LookupOptions.Queries;
using Villsource.BuzMag.MasterData.Data;
using Villsource.BuzMag.MasterData.Contracts.Documents;
using Villsource.BuzMag.MasterData.Features.v1.Common;
using Villsource.BuzMag.MasterData.Features.v1.NumberSequences.Queries;
using Villsource.ObjectValue;

namespace Villsource.BuzMag.MasterData.Features.v1.LookupOptions.Queries;

public sealed class GetNumberSequenceLookupOptionsQueryHandler(MasterDataDbContext dbContext)
    : IRequestHandler<GetNumberSequenceLookupOptionsQuery, PagedResponse<UnifiedOptionItemDto>>
{
    public async ValueTask<PagedResponse<UnifiedOptionItemDto>> Handle(GetNumberSequenceLookupOptionsQuery request, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(request);
        var (page, size) = MasterDataQueryHelpers.NormalizePage(request.PageNumber, request.PageSize);
        var src = dbContext.NumberSequenceRules.AsNoTracking().AsQueryable();
        if (request.IsActive.HasValue) src = src.Where(x => x.IsActive == request.IsActive.Value);
        if (!string.IsNullOrWhiteSpace(request.DocumentTypeCode)) { string dt = request.DocumentTypeCode.Trim().ToUpperInvariant(); src = src.Where(x => x.DocumentTypeCode == dt); }
        if (!string.IsNullOrWhiteSpace(request.LegalEntityRefId)) src = src.Where(x => x.LegalEntityRefId == request.LegalEntityRefId);
        if (!string.IsNullOrWhiteSpace(request.ScopeCode)) { string sc = request.ScopeCode.Trim().ToUpperInvariant(); src = src.Where(x => x.ScopeCode == sc); }
        if (!string.IsNullOrWhiteSpace(request.ResetPolicy)) { var rp = SequenceResetPolicy.FromKey(request.ResetPolicy); src = src.Where(x => x.ResetPolicy == rp); }
        if (!string.IsNullOrWhiteSpace(request.Keyword))
        {
            string kw = request.Keyword.Trim();
            src = MasterDataQueryHelpers.UseILike(dbContext)
                ? src.Where(x => EF.Functions.ILike(x.Code, $"%{kw}%") || EF.Functions.ILike(x.Name, $"%{kw}%") || EF.Functions.ILike(x.DocumentTypeCode, $"%{kw}%"))
                : src.Where(x => x.Code.Contains(kw, StringComparison.OrdinalIgnoreCase) || x.Name.Contains(kw, StringComparison.OrdinalIgnoreCase) || x.DocumentTypeCode.Contains(kw, StringComparison.OrdinalIgnoreCase));
        }

        long total = await src.LongCountAsync(cancellationToken).ConfigureAwait(false);
        var ordered = NumberSequenceMappings.SortMap.Apply(
            src,
            request.Sort,
            s => s.OrderBy(x => x.DocumentTypeCode).ThenByDescending(x => x.IsDefaultForDocumentType).ThenBy(x => x.Code));

        var rows = await ordered.Skip((page - 1) * size).Take(size)
            .Select(x => new
            {
                x.Code,
                x.Name,
                x.InternationalName,
                x.DocumentTypeCode,
                x.FormatTemplate,
                ResetPolicyKey = x.ResetPolicy.Key,
                x.LegalEntityRefId,
                x.ScopeCode,
                x.IsDefaultForDocumentType,
                x.IsActive
            })
            .ToListAsync(cancellationToken)
            .ConfigureAwait(false);

        return MasterDataQueryHelpers.BuildPagedResponse(rows.Select(x => new UnifiedOptionItemDto(
            x.Code, $"{x.Code} - {x.Name}", x.FormatTemplate, !x.IsActive,
            new Dictionary<string, object>
            {
                ["code"] = x.Code,
                ["internationalName"] = x.InternationalName,
                ["documentTypeCode"] = x.DocumentTypeCode,
                ["formatTemplate"] = x.FormatTemplate,
                ["resetPolicy"] = x.ResetPolicyKey,
                ["legalEntityRefId"] = x.LegalEntityRefId ?? string.Empty,
                ["scopeCode"] = x.ScopeCode ?? string.Empty,
                ["isDefaultForDocumentType"] = x.IsDefaultForDocumentType,
                ["isActive"] = x.IsActive
            })).ToList(), page, size, total);
    }
}

public sealed class GetNumberSequenceLookupOptionsQueryValidator : AbstractValidator<GetNumberSequenceLookupOptionsQuery>
{
    public GetNumberSequenceLookupOptionsQueryValidator()
    {
        RuleFor(x => x.PageNumber).GreaterThanOrEqualTo(1);
        RuleFor(x => x.PageSize).InclusiveBetween(1, 200);
        RuleFor(x => x.ResetPolicy).Must(SequenceResetPolicy.IsValidKey!)
            .When(x => !string.IsNullOrWhiteSpace(x.ResetPolicy));
    }
}

public sealed class GetMasterDataDocumentTypeLookupOptionsQueryHandler(
    MasterDataDbContext dbContext,
    IDocumentTypeRegistry documentTypeRegistry)
    : IRequestHandler<GetMasterDataDocumentTypeLookupOptionsQuery, PagedResponse<UnifiedOptionItemDto>>
{
    private static readonly SortColumnMap<DocumentTypeDefinition> SortMap = new SortColumnMap<DocumentTypeDefinition>()
        .Add("code", d => d.Code)
        .Add("name", d => d.Name)
        .Add("moduleName", d => d.ModuleName);

    public async ValueTask<PagedResponse<UnifiedOptionItemDto>> Handle(GetMasterDataDocumentTypeLookupOptionsQuery request, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(request);
        var (page, size) = MasterDataQueryHelpers.NormalizePage(request.PageNumber, request.PageSize);

        var rules = await dbContext.NumberSequenceRules.AsNoTracking()
            .Where(r => r.IsActive)
            .GroupBy(r => r.DocumentTypeCode)
            .Select(g => new { Code = g.Key, Count = g.Count(), HasDefault = g.Any(x => x.IsDefaultForDocumentType) })
            .ToDictionaryAsync(x => x.Code, StringComparer.OrdinalIgnoreCase, cancellationToken)
            .ConfigureAwait(false);

        IEnumerable<DocumentTypeDefinition> source = documentTypeRegistry.All;
        if (!string.IsNullOrWhiteSpace(request.ModuleName))
            source = source.Where(d => string.Equals(d.ModuleName, request.ModuleName.Trim(), StringComparison.OrdinalIgnoreCase));
        if (!string.IsNullOrWhiteSpace(request.Keyword))
        {
            string kw = request.Keyword.Trim();
            source = source.Where(d => d.Code.Contains(kw, StringComparison.OrdinalIgnoreCase) || d.Name.Contains(kw, StringComparison.OrdinalIgnoreCase));
        }

        var orderedDocs = SortMap.Apply(
            source.AsQueryable(),
            request.Sort,
            s => s.OrderBy(d => d.ModuleName).ThenBy(d => d.Code)).AsEnumerable();

        var mapped = orderedDocs.Select(d =>
        {
            bool hasDefault = rules.TryGetValue(d.Code, out var stat) && stat.HasDefault;
            int count = stat?.Count ?? 0;
            return new UnifiedOptionItemDto(
                d.Code, $"{d.Code} - {d.Name}", d.Description, false,
                new Dictionary<string, object>
                {
                    ["code"] = d.Code,
                    ["moduleName"] = d.ModuleName,
                    ["hasDefaultSequence"] = hasDefault,
                    ["activeRuleCount"] = count
                });
        });

        if (request.HasDefaultSequence.HasValue)
        {
            mapped = mapped.Where(i => (bool)i.Metadata["hasDefaultSequence"] == request.HasDefaultSequence.Value);
        }

        var all = mapped.ToList();
        return MasterDataQueryHelpers.BuildPagedResponse(all.Skip((page - 1) * size).Take(size).ToList(), page, size, all.Count);
    }
}

public sealed class GetMasterDataDocumentTypeLookupOptionsQueryValidator : AbstractValidator<GetMasterDataDocumentTypeLookupOptionsQuery>
{
    public GetMasterDataDocumentTypeLookupOptionsQueryValidator()
    {
        RuleFor(x => x.PageNumber).GreaterThanOrEqualTo(1);
        RuleFor(x => x.PageSize).InclusiveBetween(1, 200);
    }
}

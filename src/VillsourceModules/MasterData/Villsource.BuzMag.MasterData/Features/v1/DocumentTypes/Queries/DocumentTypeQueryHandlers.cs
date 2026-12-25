using Mediator;
using Villsource.BuzMag.MasterData.Contracts.Documents;
using Villsource.BuzMag.MasterData.Contracts.v1.DocumentTypes;
using Villsource.BuzMag.MasterData.Features.v1.EnumOptions.Queries;
using Villsource.ObjectValue;

namespace Villsource.BuzMag.MasterData.Features.v1.DocumentTypes.Queries;

public sealed class GetMasterDataDocumentTypesQueryHandler(IDocumentTypeRegistry registry)
    : IQueryHandler<GetMasterDataDocumentTypesQuery, IReadOnlyList<DocumentTypeDto>>
{
    public ValueTask<IReadOnlyList<DocumentTypeDto>> Handle(
        GetMasterDataDocumentTypesQuery query,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(query);

        IEnumerable<DocumentTypeDefinition> source = registry.All;

        if (!string.IsNullOrWhiteSpace(query.ModuleName))
        {
            string module = query.ModuleName.Trim();
            source = source.Where(d => string.Equals(d.ModuleName, module, StringComparison.OrdinalIgnoreCase));
        }

        if (!string.IsNullOrWhiteSpace(query.Keyword))
        {
            string kw = query.Keyword.Trim();
            source = source.Where(d =>
                d.Code.Contains(kw, StringComparison.OrdinalIgnoreCase)
                || d.Name.Contains(kw, StringComparison.OrdinalIgnoreCase)
                || d.ModuleName.Contains(kw, StringComparison.OrdinalIgnoreCase)
                || (d.Description?.Contains(kw, StringComparison.OrdinalIgnoreCase) == true));
        }

        IReadOnlyList<DocumentTypeDto> result = source
            .OrderBy(d => d.ModuleName, StringComparer.Ordinal)
            .ThenBy(d => d.Code, StringComparer.Ordinal)
            .Select(d => new DocumentTypeDto(d.Code, d.Name, d.ModuleName, d.Description))
            .ToList();

        return ValueTask.FromResult(result);
    }
}

public sealed class GetMasterDataDocumentTypeEnumOptionsQueryHandler(IDocumentTypeRegistry registry)
    : IRequestHandler<GetMasterDataDocumentTypeEnumOptionsQuery, IReadOnlyList<UnifiedOptionItemDto>>
{
    public ValueTask<IReadOnlyList<UnifiedOptionItemDto>> Handle(
        GetMasterDataDocumentTypeEnumOptionsQuery request,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(request);

        var items = registry.All
            .OrderBy(d => d.ModuleName, StringComparer.Ordinal)
            .ThenBy(d => d.Code, StringComparer.Ordinal)
            .Select(d => new UnifiedOptionItemDto(
                d.Code,
                d.Name,
                d.Description,
                false,
                new Dictionary<string, object>
                {
                    ["code"] = d.Code,
                    ["moduleName"] = d.ModuleName
                }));

        return ValueTask.FromResult(MasterDataEnumHelper.FilterByKeyword(items, request.Keyword));
    }
}

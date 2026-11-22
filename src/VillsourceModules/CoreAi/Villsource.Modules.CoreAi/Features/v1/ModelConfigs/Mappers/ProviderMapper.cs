using Riok.Mapperly.Abstractions;
using System.Diagnostics.CodeAnalysis;
using Villsource.Modules.CoreAi.Contracts.Constaints;
using Villsource.Modules.CoreAi.Contracts.v1.ModelConfigs;
using Villsource.Modules.CoreAi.Domain.ModelConfigs;

namespace Villsource.Modules.CoreAi.Features.v1.ModelConfigs.Mappers;

[Mapper(RequiredMappingStrategy = RequiredMappingStrategy.Target)]
public static partial class ProviderMapper
{
    [MapProperty(nameof(Provider.ReferenceId), nameof(ProviderDetailDto.RefId))]
    [MapPropertyFromSource(nameof(ProviderDetailDto.Models), Use = nameof(MapModels))]
    [MapPropertyFromSource(nameof(ProviderDetailDto.CreatedOnUtc), Use = nameof(GetCreatedOnUtc))]
    [MapPropertyFromSource(nameof(ProviderDetailDto.LastModifiedOnUtc), Use = nameof(GetLastModifiedOnUtc))]
    public static partial ProviderDetailDto ToDetailDto(this Provider entity);

    [MapProperty(nameof(Model.ReferenceId), nameof(ModelDto.RefId))]
    public static partial ModelDto ToDto(this Model model, string providerRefId);

    private static string MapLevel(IntelligentLevel level) => level.Key;

    private static DateTimeOffset GetCreatedOnUtc(Provider entity) => entity.CreatedOnUtc;

    private static DateTimeOffset? GetLastModifiedOnUtc(Provider entity) => entity.LastModifiedOnUtc;

    [SuppressMessage("Performance", "CA1859:Use concrete types when possible for improved performance")]
    private static IReadOnlyList<ModelDto> MapModels(Provider entity) =>
        entity.Models
            .Where(m => !m.IsDeleted)
            .OrderBy(m => m.Name)
            .Select(m => m.ToDto(entity.ReferenceId))
            .ToList();
}
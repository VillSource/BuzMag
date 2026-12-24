using System.Diagnostics.CodeAnalysis;
using FSH.Framework.Shared.Persistence;
using Riok.Mapperly.Abstractions;
using Villsource.FSH.Modules.People.Features.v1.Options.Specifications;
using Villsource.ObjectValue;

namespace Villsource.FSH.Modules.People.Features.v1.Options.Mappers;

[Mapper(RequiredMappingStrategy = RequiredMappingStrategy.Target)]
internal static partial class PeopleOptionMapper
{
    [MapProperty(nameof(PersonLookupRow.ReferenceId), nameof(UnifiedOptionItemDto.Value))]
    [MapProperty(nameof(PersonLookupRow.InternationalLabel), nameof(UnifiedOptionItemDto.Label))]
    [MapProperty(nameof(PersonLookupRow.PrimaryWorkEmail), nameof(UnifiedOptionItemDto.Description))]
    [MapProperty(nameof(PersonLookupRow.IsActive), nameof(UnifiedOptionItemDto.Disable), Use = nameof(InvertBool))]
    [MapPropertyFromSource(nameof(UnifiedOptionItemDto.Metadata), Use = nameof(BuildPersonMetadata))]
    internal static partial UnifiedOptionItemDto ToOptionItem(this PersonLookupRow row);

    [MapProperty(nameof(WorkerLookupRow.ReferenceId), nameof(UnifiedOptionItemDto.Value))]
    [MapProperty(nameof(WorkerLookupRow.Label), nameof(UnifiedOptionItemDto.Label))]
    [MapProperty(nameof(WorkerLookupRow.WorkerType), nameof(UnifiedOptionItemDto.Description))]
    [MapProperty(nameof(WorkerLookupRow.IsActive), nameof(UnifiedOptionItemDto.Disable), Use = nameof(InvertBool))]
    [MapPropertyFromSource(nameof(UnifiedOptionItemDto.Metadata), Use = nameof(BuildWorkerMetadata))]
    internal static partial UnifiedOptionItemDto ToOptionItem(this WorkerLookupRow row);

    internal static partial PagedResponse<UnifiedOptionItemDto> ToOptionPage(this PagedResponse<PersonLookupRow> page);

    internal static partial PagedResponse<UnifiedOptionItemDto> ToOptionPage(this PagedResponse<WorkerLookupRow> page);

    private static bool InvertBool(bool isActive) => !isActive;

    [SuppressMessage("Performance", "CA1859:Use concrete types when possible for improved performance")]
    private static IReadOnlyDictionary<string, object> BuildPersonMetadata(PersonLookupRow row) =>
        new Dictionary<string, object>(StringComparer.Ordinal)
        {
            ["localName"] = row.LocalName,
            ["userId"] = row.UserId ?? string.Empty
        };

    [SuppressMessage("Performance", "CA1859:Use concrete types when possible for improved performance")]
    private static IReadOnlyDictionary<string, object> BuildWorkerMetadata(WorkerLookupRow row) =>
        new Dictionary<string, object>(StringComparer.Ordinal)
        {
            ["personRefId"] = row.PersonRefId,
            ["legalEntityRefId"] = row.LegalEntityRefId,
            ["status"] = row.CurrentStatus
        };
}

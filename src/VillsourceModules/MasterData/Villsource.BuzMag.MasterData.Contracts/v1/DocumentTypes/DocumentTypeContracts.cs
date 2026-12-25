using Mediator;

namespace Villsource.BuzMag.MasterData.Contracts.v1.DocumentTypes;

public sealed record DocumentTypeDto(
    string Code,
    string Name,
    string ModuleName,
    string? Description = null);

public sealed record GetMasterDataDocumentTypesQuery(
    string? ModuleName = null,
    string? Keyword = null) : IQuery<IReadOnlyList<DocumentTypeDto>>;

public sealed record GetMasterDataDocumentTypeEnumOptionsQuery(
    string? Keyword = null) : IRequest<IReadOnlyList<Villsource.ObjectValue.UnifiedOptionItemDto>>;

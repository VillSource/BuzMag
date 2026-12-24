using Mediator;
using Villsource.BuzMag.Organization.Contracts.v1.DocumentTypes.Dtos;

namespace Villsource.BuzMag.Organization.Contracts.v1.DocumentTypes.Queries;

public sealed record GetDocumentTypesQuery(
    string? ModuleName = null,
    string? Keyword = null) : IRequest<IReadOnlyList<DocumentTypeDto>>;

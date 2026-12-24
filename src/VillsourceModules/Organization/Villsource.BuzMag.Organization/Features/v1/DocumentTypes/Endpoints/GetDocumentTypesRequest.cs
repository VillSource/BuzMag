namespace Villsource.BuzMag.Organization.Features.v1.DocumentTypes.Endpoints;

internal sealed record GetDocumentTypesRequest(
    string? Module = null,
    string? Keyword = null);

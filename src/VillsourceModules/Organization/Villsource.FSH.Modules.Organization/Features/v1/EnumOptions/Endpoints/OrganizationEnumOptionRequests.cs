using System.ComponentModel;

namespace Villsource.FSH.Modules.Organization.Features.v1.EnumOptions.Endpoints;

internal sealed record GetEnumOptionsRequest(
    [property: Description("Optional keyword to filter enum options by label or value.")]
    string? Keyword = null);

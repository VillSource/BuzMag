using FSH.Framework.Core.Exceptions;
using Villsource.BuzMag.MasterData.Contracts.Documents;
using Villsource.BuzMag.Organization.Domain.PositionDelegations;

namespace Villsource.BuzMag.Organization.Features.v1.PositionDelegations;

internal static class DocumentTypeScopeValidator
{
    public static void EnsureRegistered(
        IDocumentTypeRegistry documentTypeRegistry,
        DelegationType delegationType,
        string? documentTypeScope)
    {
        ArgumentNullException.ThrowIfNull(documentTypeRegistry);

        if (!delegationType.RequiresDocumentScope)
        {
            return;
        }

        var normalized = PositionDelegationRules.NormalizeDocumentScope(delegationType, documentTypeScope);
        if (string.IsNullOrWhiteSpace(normalized))
        {
            return;
        }

        var codes = normalized.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);

        var missing = codes.Where(code => !documentTypeRegistry.Exists(code)).ToArray();
        if (missing.Length > 0)
        {
            throw new NotFoundException(
                $"Unregistered document type code(s): {string.Join(", ", missing)}.");
        }
    }
}

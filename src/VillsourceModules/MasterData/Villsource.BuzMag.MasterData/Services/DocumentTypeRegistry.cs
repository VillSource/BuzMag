using Villsource.BuzMag.MasterData.Contracts.Documents;

namespace Villsource.BuzMag.MasterData.Services;

/// <summary>
/// Resolves <see cref="DocumentTypeDefinition"/> metadata contributed by all modules via DI
/// (<see cref="IDocumentTypeProvider"/>), mirroring FSH's <c>FileAccessPolicyRegistry</c>.
/// Lookup is case-insensitive. Duplicate codes use last-write-wins so tests can override entries cleanly.
/// </summary>
public sealed class DocumentTypeRegistry : IDocumentTypeRegistry
{
    private readonly Dictionary<string, DocumentTypeDefinition> _byCode;
    private readonly IReadOnlyList<DocumentTypeDefinition> _all;

    public DocumentTypeRegistry(IEnumerable<IDocumentTypeProvider> providers)
    {
        ArgumentNullException.ThrowIfNull(providers);

        _byCode = new Dictionary<string, DocumentTypeDefinition>(StringComparer.OrdinalIgnoreCase);
        foreach (var provider in providers)
        {
            if (provider is null) continue;
            foreach (var docType in provider.GetDocumentTypes())
            {
                if (docType is null) continue;
                ArgumentException.ThrowIfNullOrWhiteSpace(docType.Code);
                ArgumentException.ThrowIfNullOrWhiteSpace(docType.Name);
                ArgumentException.ThrowIfNullOrWhiteSpace(docType.ModuleName);

                var normalized = docType with
                {
                    Code = docType.Code.Trim().ToUpperInvariant(),
                    Name = docType.Name.Trim(),
                    ModuleName = docType.ModuleName.Trim(),
                    Description = string.IsNullOrWhiteSpace(docType.Description) ? null : docType.Description.Trim()
                };

                _byCode[normalized.Code] = normalized;
            }
        }

        _all = _byCode.Values
            .OrderBy(d => d.ModuleName, StringComparer.Ordinal)
            .ThenBy(d => d.Code, StringComparer.Ordinal)
            .ToList()
            .AsReadOnly();
    }

    public IReadOnlyList<DocumentTypeDefinition> All => _all;

    public DocumentTypeDefinition? Resolve(string code)
    {
        if (string.IsNullOrWhiteSpace(code)) return null;
        return _byCode.TryGetValue(code.Trim(), out var def) ? def : null;
    }

    public bool Exists(string code) => Resolve(code) is not null;
}

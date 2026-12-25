using Microsoft.Extensions.DependencyInjection;

namespace Villsource.BuzMag.MasterData.Contracts.Documents;

/// <summary>
/// Describes a business document type contributed by a module for numbering sequences,
/// approvals, and delegation scoping.
/// </summary>
public sealed record DocumentTypeDefinition(
    string Code,
    string Name,
    string ModuleName,
    string? Description = null);

/// <summary>
/// Per-module document type contributor, mirroring the FSH <c>IFileAccessPolicy</c> registration pattern.
/// Modules register implementations via <see cref="DocumentTypeRegistrationExtensions.AddDocumentTypeProvider{TProvider}"/>
/// or inline definitions via <see cref="DocumentTypeRegistrationExtensions.AddDocumentTypes"/>.
/// </summary>
public interface IDocumentTypeProvider
{
    IReadOnlyList<DocumentTypeDefinition> GetDocumentTypes();
}

/// <summary>
/// Immutable, DI-registered catalog of all module-contributed document types.
/// Lookup is case-insensitive and keyed by normalized <see cref="DocumentTypeDefinition.Code"/>.
/// </summary>
public interface IDocumentTypeRegistry
{
    IReadOnlyList<DocumentTypeDefinition> All { get; }

    DocumentTypeDefinition? Resolve(string code);

    bool Exists(string code);
}

/// <summary>
/// DI registration helpers mirroring <c>services.AddFileAccessPolicy&lt;TPolicy&gt;()</c>.
/// Usage in a module's <c>ConfigureServices</c>:
/// <code>
/// builder.Services.AddDocumentTypeProvider&lt;SalesDocumentTypeProvider&gt;();
/// // or inline:
/// builder.Services.AddDocumentTypes(new DocumentTypeDefinition("INV", "Invoice", "Finance"));
/// </code>
/// </summary>
public static class DocumentTypeRegistrationExtensions
{
    public static IServiceCollection AddDocumentTypeProvider<TProvider>(this IServiceCollection services)
        where TProvider : class, IDocumentTypeProvider
    {
        ArgumentNullException.ThrowIfNull(services);
        services.AddSingleton<IDocumentTypeProvider, TProvider>();
        return services;
    }

    public static IServiceCollection AddDocumentTypes(
        this IServiceCollection services,
        params DocumentTypeDefinition[] documentTypes)
    {
        ArgumentNullException.ThrowIfNull(services);
        ArgumentNullException.ThrowIfNull(documentTypes);

        services.AddSingleton<IDocumentTypeProvider>(new StaticDocumentTypeProvider(documentTypes));
        return services;
    }

    private sealed class StaticDocumentTypeProvider(IReadOnlyList<DocumentTypeDefinition> items) : IDocumentTypeProvider
    {
        public IReadOnlyList<DocumentTypeDefinition> GetDocumentTypes() => items;
    }
}

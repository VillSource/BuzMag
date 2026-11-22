using FSH.Framework.Core.Domain;
using Villsource.Modules.CoreAi.Contracts.Constaints;
using Villsource.Modules.CoreAi.Domain.ModelConfigs.Events;
using Villsource.Tool.UniqueKey;

namespace Villsource.Modules.CoreAi.Domain.ModelConfigs;

public sealed partial class Provider : AggregateRoot<Guid>, IAuditableEntity, ISoftDeletable
{
    private readonly List<Model> _models = [];

    private Provider() { }

    public string ReferenceId { get; } = VillsourceId.Key;
    public string Name { get; private set; } = null!;
    public string? BaseUrl { get; private set; }
    public string KeyHint { get; private set; } = null!;
    public string KeyEncrypted { get; private set; } = null!;
    public bool IsActive { get; private set; } = true;

    public IReadOnlyCollection<Model> Models => _models.AsReadOnly();

    public static Provider Create(
        string name,
        string keyHint,
        string keyEncrypted,
        string? baseUrl = null)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(name);
        ArgumentException.ThrowIfNullOrWhiteSpace(keyHint);
        ArgumentException.ThrowIfNullOrWhiteSpace(keyEncrypted);

        var entity = new Provider
        {
            Id = Guid.CreateVersion7(),
            Name = name.Trim(),
            BaseUrl = NormalizeBaseUrl(baseUrl),
            KeyHint = keyHint.Trim(),
            KeyEncrypted = keyEncrypted,
            IsActive = true
        };

        entity.AddDomainEvent(DomainEvent.Create((id, ts) =>
            new ProviderCreatedDomainEvent(
                ProviderId: entity.Id,
                Name: entity.Name,
                EventId: id,
                OccurredOnUtc: ts)));

        return entity;
    }

    public void Update(string name, string? baseUrl)
    {
        EnsureNotDeleted();
        ArgumentException.ThrowIfNullOrWhiteSpace(name);

        Name = name.Trim();
        BaseUrl = NormalizeBaseUrl(baseUrl);

        AddDomainEvent(DomainEvent.Create((id, ts) =>
            new ProviderUpdatedDomainEvent(
                ProviderId: Id,
                Name: Name,
                EventId: id,
                OccurredOnUtc: ts)));
    }

    public void RotateApiKey(string keyHint, string keyEncrypted)
    {
        EnsureNotDeleted();
        ArgumentException.ThrowIfNullOrWhiteSpace(keyHint);
        ArgumentException.ThrowIfNullOrWhiteSpace(keyEncrypted);

        KeyHint = keyHint.Trim();
        KeyEncrypted = keyEncrypted;

        AddDomainEvent(DomainEvent.Create((id, ts) =>
            new ProviderApiKeyRotatedDomainEvent(
                ProviderId: Id,
                EventId: id,
                OccurredOnUtc: ts)));
    }

    public void SetActive(bool isActive)
    {
        EnsureNotDeleted();
        IsActive = isActive;
    }

    public Model AddModel(string name, IntelligentLevel level)
    {
        EnsureNotDeleted();
        ArgumentException.ThrowIfNullOrWhiteSpace(name);
        ArgumentNullException.ThrowIfNull(level);

        var normalizedName = name.Trim();
        if (_models.Any(m => !m.IsDeleted && string.Equals(m.Name, normalizedName, StringComparison.OrdinalIgnoreCase)))
        {
            throw new InvalidOperationException($"Model '{normalizedName}' already exists under provider '{Name}'.");
        }

        var model = Model.Create(providerId: Id, name: normalizedName, level: level);
        _models.Add(model);
        return model;
    }

    public Model UpdateModel(string modelRefId, string name, IntelligentLevel level, bool isActive)
    {
        EnsureNotDeleted();
        ArgumentException.ThrowIfNullOrWhiteSpace(modelRefId);
        ArgumentException.ThrowIfNullOrWhiteSpace(name);
        ArgumentNullException.ThrowIfNull(level);

        var model = FindActiveModelOrThrow(modelRefId);
        var normalizedName = name.Trim();

        if (_models.Any(m => !m.IsDeleted
                             && m.Id != model.Id
                             && string.Equals(m.Name, normalizedName, StringComparison.OrdinalIgnoreCase)))
        {
            throw new InvalidOperationException($"Model '{normalizedName}' already exists under provider '{Name}'.");
        }

        model.Update(name: normalizedName, level: level, isActive: isActive);
        return model;
    }

    public void RemoveModel(string modelRefId, string? deletedBy = null)
    {
        EnsureNotDeleted();
        var model = FindActiveModelOrThrow(modelRefId);
        model.Delete(deletedBy: deletedBy, deletedOnUtc: DateTimeOffset.UtcNow);
    }

    public void Delete(string? deletedBy = null)
    {
        if (IsDeleted)
        {
            return;
        }

        var now = DateTimeOffset.UtcNow;
        DeletedOnUtc = now;
        DeletedBy = deletedBy;
        IsDeleted = true;
        IsActive = false;

        foreach (var model in _models.Where(m => !m.IsDeleted))
        {
            model.Delete(deletedBy: deletedBy, deletedOnUtc: now);
        }

        AddDomainEvent(DomainEvent.Create((id, ts) =>
            new ProviderDeletedDomainEvent(
                ProviderId: Id,
                EventId: id,
                OccurredOnUtc: ts)));
    }

    private Model FindActiveModelOrThrow(string modelRefId) =>
        _models.FirstOrDefault(m => !m.IsDeleted && m.ReferenceId == modelRefId)
        ?? throw new KeyNotFoundException($"Model '{modelRefId}' was not found under provider '{ReferenceId}'.");

    private static string? NormalizeBaseUrl(string? baseUrl) =>
        string.IsNullOrWhiteSpace(baseUrl) ? null : baseUrl.Trim().TrimEnd('/');

    private void EnsureNotDeleted()
    {
        if (IsDeleted)
        {
            throw new InvalidOperationException($"Provider '{Id}' has already been deleted.");
        }
    }
}
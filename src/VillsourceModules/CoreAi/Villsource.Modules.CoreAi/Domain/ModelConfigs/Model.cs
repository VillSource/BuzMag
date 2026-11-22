using FSH.Framework.Core.Domain;
using Villsource.Modules.CoreAi.Contracts.Constaints;
using Villsource.Tool.UniqueKey;

namespace Villsource.Modules.CoreAi.Domain.ModelConfigs;

public sealed partial class Model : BaseEntity<Guid>, IAuditableEntity, ISoftDeletable
{
    private Model() { }

    public string ReferenceId { get; } = VillsourceId.Key;
    public string Name { get; private set; } = null!;
    public IntelligentLevel Level { get; private set; } = null!;
    public bool IsActive { get; private set; } = true;

    public Guid ProviderId { get; private set; }
    public Provider Provider { get; private set; } = null!;

    internal static Model Create(Guid providerId, string name, IntelligentLevel level)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(name);
        ArgumentNullException.ThrowIfNull(level);

        return new Model
        {
            Id = Guid.CreateVersion7(),
            ProviderId = providerId,
            Name = name.Trim(),
            Level = level,
            IsActive = true
        };
    }

    internal void Update(string name, IntelligentLevel level, bool isActive)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(name);
        ArgumentNullException.ThrowIfNull(level);

        Name = name.Trim();
        Level = level;
        IsActive = isActive;
    }

    internal void Delete(string? deletedBy, DateTimeOffset deletedOnUtc)
    {
        if (IsDeleted)
        {
            return;
        }

        DeletedOnUtc = deletedOnUtc;
        DeletedBy = deletedBy;
        IsDeleted = true;
        IsActive = false;
    }
}
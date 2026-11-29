namespace Villsource.ObjectValue;

public sealed record UnifiedOptionItemDto(
    string Value,
    string Label,
    string? Description,
    bool Disable,
    IReadOnlyDictionary<string, object> Metadata);
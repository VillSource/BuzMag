using Thinktecture;

namespace Villsource.BuzMag.MasterData.Contracts.Constants;

[SmartEnum<string>]
public sealed partial class SequenceOverflowPolicy
{
    public static readonly SequenceOverflowPolicy Expand = new("EXPAND", "Expand Width", "Expands digit width beyond PaddingLength when numbers exceed capacity.");
    public static readonly SequenceOverflowPolicy Throw = new("THROW", "Throw Error", "Rejects generation with HTTP 409 Conflict when MaxNumber is exceeded.");

    public string DisplayName { get; }
    public string Description { get; }

    public static string AllowedKeysDescription => string.Join(", ", Items.Select(i => i.Key));

    public static SequenceOverflowPolicy FromKey(string key)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(key);
        var normalized = key.Trim().ToUpperInvariant();
        if (!TryGet(normalized, out var result))
        {
            throw new ArgumentException($"Invalid sequence overflow policy '{key}'. Allowed values: {AllowedKeysDescription}.", nameof(key));
        }

        return result;
    }

    public static bool IsValidKey(string? key) =>
        !string.IsNullOrWhiteSpace(key) && TryGet(key.Trim().ToUpperInvariant(), out _);
}

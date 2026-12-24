using Thinktecture;

namespace Villsource.BuzMag.MasterData.Contracts.Constants;

[SmartEnum<string>]
public sealed partial class ExchangeRateType
{
    public static readonly ExchangeRateType Spot = new("SPOT", "Spot Rate", "Market spot exchange rate.", 1);
    public static readonly ExchangeRateType Buying = new("BUYING", "Buying Rate", "Bank buying rate for inbound currency conversion.", 2);
    public static readonly ExchangeRateType Selling = new("SELLING", "Selling Rate", "Bank selling rate for outbound currency conversion.", 3);
    public static readonly ExchangeRateType Average = new("AVERAGE", "Average Rate", "Period average rate for financial reporting.", 4);
    public static readonly ExchangeRateType Custom = new("CUSTOM", "Custom Rate", "Tenant-defined contractual or pegged rate.", 5);

    public string DisplayName { get; }
    public string Description { get; }
    public int SortOrder { get; }

    public static string AllowedKeysDescription => string.Join(", ", Items.Select(i => i.Key));

    public static ExchangeRateType FromKey(string key)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(key);
        var normalized = key.Trim().ToUpperInvariant();
        if (!TryGet(normalized, out var result))
        {
            throw new ArgumentException($"Invalid exchange rate type '{key}'. Allowed values: {AllowedKeysDescription}.", nameof(key));
        }

        return result;
    }

    public static bool IsValidKey(string? key) =>
        !string.IsNullOrWhiteSpace(key) && TryGet(key.Trim().ToUpperInvariant(), out _);
}

using Thinktecture;

namespace Villsource.BuzMag.MasterData.Contracts.Constants;

[SmartEnum<string>]
public sealed partial class TaxType
{
    public static readonly TaxType Vat = new("VAT", "Value Added Tax", "Standard VAT on goods and services.", false, true, 1);
    public static readonly TaxType Gst = new("GST", "Goods & Services Tax", "Broad-based consumption tax.", false, true, 2);
    public static readonly TaxType Withholding = new("WITHHOLDING", "Withholding Tax (WHT)", "Tax deducted at source upon payment.", true, false, 3);
    public static readonly TaxType SalesTax = new("SALES_TAX", "Sales Tax", "Point-of-sale consumption tax.", false, true, 4);
    public static readonly TaxType SpecificBusinessTax = new("SPECIFIC_BUSINESS_TAX", "Specific Business Tax (SBT)", "Thai Revenue Dept specific business tax.", false, false, 5);
    public static readonly TaxType Exempt = new("EXEMPT", "Tax Exempt", "Transactions exempt from tax.", false, false, 6);

    public string DisplayName { get; }
    public string Description { get; }
    public bool IsWithholding { get; }
    public bool AllowsInclusive { get; }
    public int SortOrder { get; }

    public static string AllowedKeysDescription => string.Join(", ", Items.Select(i => i.Key));

    public static TaxType FromKey(string key)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(key);
        var normalized = key.Trim().ToUpperInvariant();
        if (!TryGet(normalized, out var result))
        {
            throw new ArgumentException($"Invalid tax type '{key}'. Allowed values: {AllowedKeysDescription}.", nameof(key));
        }

        return result;
    }

    public static bool IsValidKey(string? key) =>
        !string.IsNullOrWhiteSpace(key) && TryGet(key.Trim().ToUpperInvariant(), out _);
}

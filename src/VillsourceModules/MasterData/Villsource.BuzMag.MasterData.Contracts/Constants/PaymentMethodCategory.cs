using Thinktecture;

namespace Villsource.BuzMag.MasterData.Contracts.Constants;

[SmartEnum<string>]
public sealed partial class PaymentMethodCategory
{
    public static readonly PaymentMethodCategory Cash = new("CASH", "Cash", "Physical currency payment.", false, false, 1);
    public static readonly PaymentMethodCategory BankTransfer = new("BANK_TRANSFER", "Bank Transfer", "Electronic bank-to-bank transfer.", true, true, 2);
    public static readonly PaymentMethodCategory Card = new("CARD", "Credit / Debit Card", "Card network payment.", false, true, 3);
    public static readonly PaymentMethodCategory DigitalWallet = new("DIGITAL_WALLET", "Digital Wallet / QR", "Instant wallet or QR payment (e.g. PromptPay).", false, true, 4);
    public static readonly PaymentMethodCategory Cheque = new("CHEQUE", "Cheque", "Bank cheque requiring clearing date.", true, true, 5);
    public static readonly PaymentMethodCategory CreditNote = new("CREDIT_NOTE", "Credit Note Offset", "Settlement via issued credit note.", false, true, 6);
    public static readonly PaymentMethodCategory Other = new("OTHER", "Other", "Custom settlement channel.", false, false, 7);

    public string DisplayName { get; }
    public string Description { get; }
    public bool DefaultRequiresBank { get; }
    public bool DefaultRequiresRefNo { get; }
    public int SortOrder { get; }

    public static string AllowedKeysDescription => string.Join(", ", Items.Select(i => i.Key));

    public static PaymentMethodCategory FromKey(string key)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(key);
        var normalized = key.Trim().ToUpperInvariant();
        if (!TryGet(normalized, out var result))
        {
            throw new ArgumentException($"Invalid payment method category '{key}'. Allowed values: {AllowedKeysDescription}.", nameof(key));
        }

        return result;
    }

    public static bool IsValidKey(string? key) =>
        !string.IsNullOrWhiteSpace(key) && TryGet(key.Trim().ToUpperInvariant(), out _);
}

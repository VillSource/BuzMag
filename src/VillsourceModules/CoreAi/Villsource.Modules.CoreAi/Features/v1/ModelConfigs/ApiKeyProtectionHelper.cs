using Microsoft.AspNetCore.DataProtection;

namespace Villsource.Modules.CoreAi.Features.v1.ModelConfigs;

internal static class ApiKeyProtectionHelper
{
    private const string Purpose = "Villsource.CoreAi.Provider.ApiKey.v1";

    public static (string KeyHint, string KeyEncrypted) Protect(
        IDataProtectionProvider dataProtectionProvider,
        string rawApiKey)
    {
        ArgumentNullException.ThrowIfNull(dataProtectionProvider);
        ArgumentException.ThrowIfNullOrWhiteSpace(rawApiKey);

        var trimmed   = rawApiKey.Trim();
        var protector = dataProtectionProvider.CreateProtector(Purpose);
        var encrypted = protector.Protect(trimmed);
        var hint      = trimmed.Length <= 8
            ? $"{trimmed[..Math.Min(2, trimmed.Length)]}***"
            : $"{trimmed[..4]}...{trimmed[^4..]}";

        return (hint, encrypted);
    }
}
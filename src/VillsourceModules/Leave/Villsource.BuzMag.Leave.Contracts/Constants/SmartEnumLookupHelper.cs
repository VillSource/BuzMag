using System.Diagnostics.CodeAnalysis;

namespace Villsource.BuzMag.Leave.Contracts.Constants;

internal static class SmartEnumLookupHelper
{
    public static bool TryNormalizeKey(string? key, [NotNullWhen(true)] out string? normalized)
    {
        if (string.IsNullOrWhiteSpace(key))
        {
            normalized = null;
            return false;
        }

        normalized = key.Trim().ToUpperInvariant();
        return true;
    }
}

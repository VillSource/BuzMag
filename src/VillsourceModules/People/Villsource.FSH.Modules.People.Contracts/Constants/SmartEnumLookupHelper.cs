namespace Villsource.FSH.Modules.People.Contracts.Constants;

internal static class SmartEnumLookupHelper
{
    public static bool TryNormalizeKey(string? rawKey, out string normalized)
    {
        if (string.IsNullOrWhiteSpace(rawKey))
        {
            normalized = string.Empty;
            return false;
        }

        // Fast path: already trimmed & uppercase ASCII (zero string allocation)
        bool alreadyCanonical = rawKey[0] != ' ' && rawKey[^1] != ' ';
        if (alreadyCanonical)
        {
            for (int i = 0; i < rawKey.Length; i++)
            {
                char c = rawKey[i];
                if (c is >= 'a' and <= 'z')
                {
                    alreadyCanonical = false;
                    break;
                }
            }
        }

        normalized = alreadyCanonical ? rawKey : rawKey.Trim().ToUpperInvariant();
        return normalized.Length > 0;
    }
}

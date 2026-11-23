using Microsoft.AspNetCore.DataProtection;

namespace Villsource.Modules.CoreAi.Security;

public interface IAiApiKeyProtector
{
    string Protect(string plainTextApiKey);
    string Unprotect(string protectedApiKey);
}

public sealed class AiApiKeyProtector(IDataProtectionProvider provider) : IAiApiKeyProtector
{
    private readonly IDataProtector _protector =
        provider.CreateProtector(typeof(AiApiKeyProtector).FullName ?? "AIApiKeyProtector");

    public string Protect(string plainTextApiKey)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(plainTextApiKey);
        return _protector.Protect(plainTextApiKey);
    }

    public string Unprotect(string protectedApiKey)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(protectedApiKey);
        return _protector.Unprotect(protectedApiKey);
    }
}
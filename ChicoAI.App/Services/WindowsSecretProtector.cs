using System.Security.Cryptography;
using System.Text;

namespace ChicoAI.App.Services;

/// <summary>Usa a proteção do próprio Windows: só o mesmo usuário, no mesmo computador, recupera o segredo.</summary>
public sealed class WindowsSecretProtector : ISecretProtector
{
    public string Protect(string secret)
    {
        if (secret.Length == 0)
        {
            return "";
        }

        byte[] encrypted = ProtectedData.Protect(
            Encoding.UTF8.GetBytes(secret), optionalEntropy: null, DataProtectionScope.CurrentUser);
        return Convert.ToBase64String(encrypted);
    }

    public string Unprotect(string? protectedSecret)
    {
        if (string.IsNullOrEmpty(protectedSecret))
        {
            return "";
        }

        try
        {
            byte[] secret = ProtectedData.Unprotect(
                Convert.FromBase64String(protectedSecret), optionalEntropy: null, DataProtectionScope.CurrentUser);
            return Encoding.UTF8.GetString(secret);
        }
        catch (Exception error) when (error is FormatException or CryptographicException)
        {
            // Veio de outro usuário ou foi alterado à mão. A pessoa informa o segredo de novo.
            return "";
        }
    }
}

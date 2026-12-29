using System.Security.Cryptography;

namespace ChicoAI.App.Services;

/// <summary>Protege um segredo, como um token, antes de ele ir para o disco.</summary>
public interface ISecretProtector
{
    /// <summary>Criptografa o segredo. Vazio continua vazio.</summary>
    /// <exception cref="CryptographicException">Não foi possível criptografar.</exception>
    string Protect(string secret);

    /// <summary>Recupera o segredo. Devolve vazio se ele não puder ser lido, como em outro computador.</summary>
    string Unprotect(string? protectedSecret);
}

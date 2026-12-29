using System.Security.Cryptography;
using ChicoAI.App.Services;

namespace ChicoAI.Tests;

/// <summary>Só marca o segredo, para o teste ver se ele passou por aqui.</summary>
internal sealed class FakeSecretProtector : ISecretProtector
{
    private const string Mark = "protegido:";

    public bool Fails { get; set; }

    public string Protect(string secret) =>
        Fails ? throw new CryptographicException() : secret.Length == 0 ? "" : Mark + secret;

    public string Unprotect(string? protectedSecret) =>
        protectedSecret?.StartsWith(Mark, StringComparison.Ordinal) is true ? protectedSecret[Mark.Length..] : "";
}
